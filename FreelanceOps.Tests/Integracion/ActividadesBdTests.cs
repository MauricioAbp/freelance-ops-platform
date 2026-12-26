using Microsoft.Extensions.Configuration;
using Dapper;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Tests.Integracion;

// Tabla Actividad, vistas de seguimientos e historial, y su integración con los SP del ciclo de la cotización
[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class ActividadesBdTests
{
    private static async Task<int> ErrorAsync(Func<Task> accion)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(accion);
        return ex.Number;
    }

    private static async Task<List<dynamic>> FilasAsync(string sql, object? param = null)
    {
        using var cn = Bd.Conectar();
        return (await cn.QueryAsync(sql, param)).ToList();
    }

    // La base es compartida entre tests: siempre se filtra por el cliente propio
    private static Task<List<dynamic>> PendientesDeAsync(int clienteId) =>
        FilasAsync("SELECT * FROM dbo.vw_SeguimientosPendientes WHERE ClienteId = @clienteId ORDER BY ProximaAccionFecha", new { clienteId });

    private static Task<List<dynamic>> HistorialDeAsync(int clienteId) =>
        FilasAsync("SELECT * FROM dbo.vw_HistorialCliente WHERE ClienteId = @clienteId ORDER BY Fecha, ReferenciaId", new { clienteId });

    // ---------- CHECK de la tabla ----------

    [Fact]
    public async Task Tabla_TipoInvalido_ViolaCheck()
    {
        var cli = await Bd.NuevoClienteAsync();
        Assert.Equal(547, await ErrorAsync(() => Bd.NuevaActividadAsync(cli, tipo: "VISITA")));
    }

    [Fact]
    public async Task Tabla_SeguimientoIncompleto_ViolaCheck()
    {
        var cli = await Bd.NuevoClienteAsync();
        Assert.Equal(547, await ErrorAsync(() =>
            Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today.AddDays(1), proximaAccion: null)));
        Assert.Equal(547, await ErrorAsync(() =>
            Bd.NuevaActividadAsync(cli, proximaFecha: null, proximaAccion: "Llamar")));
    }

    [Fact]
    public async Task Tabla_CompletadaSinSeguimiento_ViolaCheck()
    {
        var cli = await Bd.NuevoClienteAsync();
        Assert.Equal(547, await ErrorAsync(() => Bd.NuevaActividadAsync(cli, completada: true)));
    }

    [Fact]
    public async Task Tabla_ClienteInexistente_ViolaForeignKey()
    {
        Assert.Equal(547, await ErrorAsync(() => Bd.NuevaActividadAsync(int.MaxValue)));
    }

    // ---------- vw_SeguimientosPendientes ----------

    [Fact]
    public async Task Pendientes_CalculaDiasRestantes_YElAtrasadoEsNegativo()
    {
        var cli = await Bd.NuevoClienteAsync();
        await Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today.AddDays(-2), proximaAccion: "Atrasado");
        await Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today, proximaAccion: "Hoy");
        await Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today.AddDays(5), proximaAccion: "Futuro");

        var filas = await PendientesDeAsync(cli);

        Assert.Equal(new[] { -2, 0, 5 }, filas.Select(f => (int)f.DiasRestantes).ToArray());
    }

    [Fact]
    public async Task Pendientes_ExcluyeCompletadasSinSeguimientoYClientesInactivos()
    {
        var cli = await Bd.NuevoClienteAsync();
        await Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today, proximaAccion: "Hecha", completada: true);
        await Bd.NuevaActividadAsync(cli, nota: "Solo una nota");
        var visible = await Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today, proximaAccion: "Pendiente");

        var filas = await PendientesDeAsync(cli);
        Assert.Equal(visible, (int)Assert.Single(filas).Id);

        await Bd.EscalarAsync<int>("UPDATE dbo.Cliente SET Activo = 0 WHERE Id = @cli; SELECT 1", new { cli });
        Assert.Empty(await PendientesDeAsync(cli));
    }

    // ---------- vw_HistorialCliente ----------

    [Fact]
    public async Task Historial_RecorreElFlujoCompletoDelCliente()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);
        await Bd.NuevaActividadAsync(cli, tipo: "LLAMADA", nota: "Primer contacto", cotizacionId: cot);
        await Bd.EnviarCotizacionAsync(cot);
        var proyecto = await Bd.AceptarCotizacionAsync(cot);
        await Bd.RegistrarPagoAsync(proyecto, 100m);

        var eventos = (await HistorialDeAsync(cli)).Select(f => (string)f.Evento).ToList();

        Assert.Contains("LLAMADA", eventos);
        Assert.Contains("COT_CREADA", eventos);
        Assert.Contains("COT_ENVIADA", eventos);
        Assert.Contains("COT_ACEPTADA", eventos);
        Assert.Contains("PROY_INICIADO", eventos);
        Assert.Contains("PAGO", eventos);
    }

    [Fact]
    public async Task Historial_NoMezclaClientes()
    {
        var cotA = await Bd.NuevaCotizacionAsync("ENVIADA");
        var cotB = await Bd.NuevaCotizacionAsync("ENVIADA");
        var cliA = await Bd.ClienteDeAsync(cotA);
        var cliB = await Bd.ClienteDeAsync(cotB);
        await Bd.NuevaActividadAsync(cliB, nota: "Solo de B");

        var filasA = await HistorialDeAsync(cliA);

        Assert.All(filasA, f => Assert.Equal(cliA, (int)f.ClienteId));
        Assert.DoesNotContain(filasA, f => (string?)f.Detalle == "Solo de B");
    }

    [Fact]
    public async Task Historial_RechazoMuestraElMotivoEnElDetalle()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);
        await Bd.EnviarCotizacionAsync(cot);
        await Bd.RechazarCotizacionAsync(cot, "PRECIO", "Muy caro");

        var rechazo = (await HistorialDeAsync(cli)).Single(f => (string)f.Evento == "COT_RECHAZADA");

        Assert.Contains("Muy caro", (string)rechazo.Detalle);
    }

    // ---------- Integración con los SP del ciclo ----------

    [Fact]
    public async Task Enviar_ConSeguimientoDias_CreaUnSeguimientoPendiente()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);

        await Bd.EnviarCotizacionAsync(cot, seguimientoDias: 3);

        var fila = Assert.Single(await PendientesDeAsync(cli));
        Assert.Equal(3, (int)fila.DiasRestantes);
        Assert.Equal(cot, (int)fila.CotizacionId);
    }

    [Fact]
    public async Task Enviar_SinSeguimientoDias_NoCreaActividad()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);

        await Bd.EnviarCotizacionAsync(cot);

        Assert.Empty(await PendientesDeAsync(cli));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public async Task Enviar_SeguimientoDiasFueraDeRango_Falla50036_YNoCambiaNada(int dias)
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);

        Assert.Equal(50036, await ErrorAsync(() => Bd.EnviarCotizacionAsync(cot, seguimientoDias: dias)));

        Assert.Equal("BORRADOR", await Bd.EscalarAsync<string>("SELECT Estado FROM dbo.Cotizacion WHERE Id = @cot", new { cot }));
        Assert.Empty(await PendientesDeAsync(cli));
    }

    [Fact]
    public async Task Aceptar_CierraLosSeguimientosDeEsaCotizacion()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);
        await Bd.EnviarCotizacionAsync(cot, seguimientoDias: 2);
        var otra = await Bd.NuevaActividadAsync(cli, proximaFecha: DateTime.Today, proximaAccion: "Sin relación");

        await Bd.AceptarCotizacionAsync(cot);

        // Solo queda el seguimiento que no era de esta cotización
        Assert.Equal(otra, (int)Assert.Single(await PendientesDeAsync(cli)).Id);
    }

    [Fact]
    public async Task Rechazar_CierraLosSeguimientosDeEsaCotizacion()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR");
        var cli = await Bd.ClienteDeAsync(cot);
        await Bd.EnviarCotizacionAsync(cot, seguimientoDias: 2);

        await Bd.RechazarCotizacionAsync(cot, "PRECIO");

        Assert.Empty(await PendientesDeAsync(cli));
    }

    // ---------- Servicio real contra SQL Server ----------

    private static ActividadService CrearServicio()
    {
        var options = new DbContextOptionsBuilder<FreelanceOpsContext>().UseSqlServer(Bd.Cs).Options;
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:FreelanceOps"] = Bd.Cs })
            .Build();
        return new ActividadService(new FreelanceOpsContext(options), new DbConnectionFactory(config));
    }

    [Fact]
    public async Task Servicio_CrearListarYCompletar_FuncionaDePuntaAPunta()
    {
        var svc = CrearServicio();
        var cli = await Bd.NuevoClienteAsync();
        var prox = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        var a = await svc.CrearAsync(new CrearActividadDto(cli, null, "whatsapp", "Pidió cambios", null, prox, "Enviar versión 2"));

        var pendientes = await svc.ListarPendientesAsync(7, cli);
        Assert.Equal(a.Id, Assert.Single(pendientes).Id);

        Assert.True(await svc.CompletarAsync(a.Id));
        Assert.Empty(await svc.ListarPendientesAsync(7, cli));

        var historial = await svc.HistorialAsync(cli, 50);
        Assert.Equal("WHATSAPP", Assert.Single(historial!).Evento);
    }
}
