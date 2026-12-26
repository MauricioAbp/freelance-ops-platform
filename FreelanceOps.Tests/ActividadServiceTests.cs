using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

// Reglas de ActividadService que no necesitan SQL Server (EF InMemory)
public class ActividadServiceTests
{
    private static async Task<(ActividadService svc, FreelanceOpsContext db, int clienteId)> Preparar(bool activo = true)
    {
        var db = TestHelpers.CrearContexto();
        var c = new Cliente { Nombre = "Cliente demo", Activo = activo };
        db.Clientes.Add(c);
        await db.SaveChangesAsync();
        return (new ActividadService(db, TestHelpers.CrearFactory()), db, c.Id);
    }

    private static CrearActividadDto Dto(
        int clienteId, string tipo = "LLAMADA", string nota = "Hablamos del alcance", int? cotizacionId = null,
        DateTime? fecha = null, DateOnly? proxFecha = null, string? proxAccion = null) =>
        new(clienteId, cotizacionId, tipo, nota, fecha, proxFecha, proxAccion);

    [Fact]
    public async Task Crear_Valida_GuardaYNormalizaElTipo()
    {
        var (svc, db, cli) = await Preparar();

        var r = await svc.CrearAsync(Dto(cli, tipo: " llamada ", nota: "  Pidió ajustes  "));

        Assert.Equal("LLAMADA", r.Tipo);
        Assert.Equal("Pidió ajustes", r.Nota);
        Assert.False(r.Completada);
        Assert.Single(db.Actividades);
    }

    [Fact]
    public async Task Crear_ConSeguimientoCompleto_Guarda()
    {
        var (svc, _, cli) = await Preparar();
        var fecha = DateOnly.FromDateTime(DateTime.Today.AddDays(3));

        var r = await svc.CrearAsync(Dto(cli, proxFecha: fecha, proxAccion: "Enviar propuesta"));

        Assert.Equal(fecha, r.ProximaAccionFecha);
        Assert.Equal("Enviar propuesta", r.ProximaAccion);
    }

    [Fact]
    public async Task Crear_SinFecha_UsaAhora()
    {
        var (svc, _, cli) = await Preparar();
        var antes = DateTime.Now.AddSeconds(-1);

        var r = await svc.CrearAsync(Dto(cli));

        Assert.InRange(r.Fecha, antes, DateTime.Now.AddSeconds(1));
    }

    [Theory]
    [InlineData("VISITA")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_TipoInvalido_Lanza(string tipo)
    {
        var (svc, db, cli) = await Preparar();

        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, tipo: tipo)));
        Assert.Empty(db.Actividades);
    }

    [Fact]
    public async Task Crear_NotaVacia_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, nota: "   ")));
    }

    [Fact]
    public async Task Crear_ClienteInexistente_Lanza()
    {
        var (svc, _, _) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(999)));
    }

    [Fact]
    public async Task Crear_ClienteInactivo_Lanza()
    {
        var (svc, _, cli) = await Preparar(activo: false);
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli)));
    }

    [Fact]
    public async Task Crear_CotizacionInexistente_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, cotizacionId: 999)));
    }

    [Fact]
    public async Task Crear_CotizacionDeOtroCliente_Lanza()
    {
        var (svc, db, cli) = await Preparar();
        var otro = new Cliente { Nombre = "Otro", Activo = true };
        db.Clientes.Add(otro);
        await db.SaveChangesAsync();
        var cot = new Cotizacion { ClienteId = otro.Id, Estado = "BORRADOR" };
        db.Cotizacions.Add(cot);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, cotizacionId: cot.Id)));
    }

    [Fact]
    public async Task Crear_CotizacionDelMismoCliente_Guarda()
    {
        var (svc, db, cli) = await Preparar();
        var cot = new Cotizacion { ClienteId = cli, Estado = "ENVIADA" };
        db.Cotizacions.Add(cot);
        await db.SaveChangesAsync();

        var r = await svc.CrearAsync(Dto(cli, cotizacionId: cot.Id));

        Assert.Equal(cot.Id, r.CotizacionId);
    }

    [Fact]
    public async Task Crear_SoloFechaDeSeguimiento_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        var f = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, proxFecha: f)));
    }

    [Fact]
    public async Task Crear_SoloTextoDeSeguimiento_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, proxAccion: "Llamar")));
    }

    [Fact]
    public async Task Crear_SeguimientoEnElPasado_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        var ayer = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, proxFecha: ayer, proxAccion: "Llamar")));
    }

    [Fact]
    public async Task Crear_SeguimientoParaHoy_EsValido()
    {
        var (svc, _, cli) = await Preparar();
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var r = await svc.CrearAsync(Dto(cli, proxFecha: hoy, proxAccion: "Llamar"));
        Assert.Equal(hoy, r.ProximaAccionFecha);
    }

    [Fact]
    public async Task Crear_ActividadFutura_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(cli, fecha: DateTime.Now.AddDays(2))));
    }

    // ---------- Completar ----------

    [Fact]
    public async Task Completar_ConSeguimiento_LaMarcaHecha()
    {
        var (svc, db, cli) = await Preparar();
        var a = await svc.CrearAsync(Dto(cli,
            proxFecha: DateOnly.FromDateTime(DateTime.Today.AddDays(1)), proxAccion: "Llamar"));

        Assert.True(await svc.CompletarAsync(a.Id));
        Assert.True(db.Actividades.Single().Completada);
    }

    [Fact]
    public async Task Completar_DosVeces_NoFalla()
    {
        var (svc, _, cli) = await Preparar();
        var a = await svc.CrearAsync(Dto(cli,
            proxFecha: DateOnly.FromDateTime(DateTime.Today.AddDays(1)), proxAccion: "Llamar"));

        Assert.True(await svc.CompletarAsync(a.Id));
        Assert.True(await svc.CompletarAsync(a.Id));
    }

    [Fact]
    public async Task Completar_SinSeguimiento_Lanza()
    {
        var (svc, _, cli) = await Preparar();
        var a = await svc.CrearAsync(Dto(cli));
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CompletarAsync(a.Id));
    }

    [Fact]
    public async Task Completar_Inexistente_DevuelveFalse()
    {
        var (svc, _, _) = await Preparar();
        Assert.False(await svc.CompletarAsync(999));
    }

    // ---------- Validaciones previas a la consulta (no tocan la BD) ----------

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public async Task ListarPendientes_DiasFueraDeRango_Lanza(int dias)
    {
        var (svc, _, _) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.ListarPendientesAsync(dias, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public async Task Historial_LimiteFueraDeRango_Lanza(int limite)
    {
        var (svc, _, cli) = await Preparar();
        await Assert.ThrowsAsync<ArgumentException>(() => svc.HistorialAsync(cli, limite));
    }

    [Fact]
    public async Task Historial_ClienteInexistente_DevuelveNull()
    {
        var (svc, _, _) = await Preparar();
        Assert.Null(await svc.HistorialAsync(999, 50));
    }
}
