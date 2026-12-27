using System.Data;
using Dapper;
using FreelanceOps.Api.DTOs;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

// La base de pruebas es compartida: cada test mueve sus datos a un año propio y filtra por él
[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class ReportesBdTests
{
    private static async Task EjecutarAsync(string sql, object? param = null)
    {
        using var cn = Bd.Conectar();
        await cn.ExecuteAsync(sql, param);
    }

    private static async Task<List<T>> ReporteAsync<T>(string procedimiento, int anio)
    {
        using var cn = Bd.Conectar();
        return (await cn.QueryAsync<T>(
            procedimiento,
            new { Desde = new DateTime(anio, 1, 1), Hasta = new DateTime(anio, 12, 31) },
            commandType: CommandType.StoredProcedure)).ToList();
    }

    [Fact]
    public async Task Trigger_RegistraElAltaYSoloLosCambiosDeEtapa()
    {
        var cliente = await Bd.NuevoClienteAsync();

        await EjecutarAsync("UPDATE dbo.Cliente SET Notas = N'x' WHERE Id = @cliente", new { cliente });
        await EjecutarAsync("UPDATE dbo.Cliente SET Etapa = 'CONTACTADO' WHERE Id = @cliente", new { cliente });

        Assert.Equal("CLIENTE,CONTACTADO", await Bd.EscalarAsync<string>(
            "SELECT STRING_AGG(Etapa, ',') WITHIN GROUP (ORDER BY Id) FROM dbo.EtapaHistorial WHERE ClienteId = @cliente",
            new { cliente }));
    }

    [Fact]
    public async Task Embudo_CuentaLaCohorteYLosDiasPorEtapa()
    {
        var cliente = await Bd.NuevoClienteAsync();
        await EjecutarAsync(
            """
            UPDATE dbo.Cliente SET Etapa = 'CONTACTADO' WHERE Id = @cliente;
            DELETE dbo.EtapaHistorial WHERE ClienteId = @cliente;
            INSERT dbo.EtapaHistorial (ClienteId, Etapa, Fecha) VALUES
                (@cliente, 'NUEVO', '20010110'), (@cliente, 'CONTACTADO', '20010114');
            """, new { cliente });

        var filas = await ReporteAsync<EmbudoEtapaDto>("dbo.sp_ReporteEmbudo", 2001);

        Assert.Equal(5, filas.Count);
        var nuevo = filas.Single(f => f.Etapa == "NUEVO");
        Assert.Equal(1, nuevo.Alcanzaron);
        Assert.Equal(4m, nuevo.DiasPromedio);
        Assert.Equal(1, filas.Single(f => f.Etapa == "CONTACTADO").Actuales);
    }

    [Fact]
    public async Task Origen_SumaLoCobradoSinPagosAnulados()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);
        await Bd.RegistrarPagoAsync(proyecto, 200m);
        var anulado = await Bd.RegistrarPagoAsync(proyecto, 100m);
        await EjecutarAsync(
            """
            UPDATE dbo.Pago SET FechaAnulacion = SYSDATETIME(), MotivoAnulacion = N'x' WHERE Id = @pago;
            UPDATE dbo.Cliente SET Origen = 'FLYER', FechaRegistro = '20020301'
            WHERE Id = (SELECT ClienteId FROM dbo.Proyecto WHERE Id = @proyecto);
            """, new { pago = (int)anulado.PagoId, proyecto });

        var fila = Assert.Single(await ReporteAsync<OrigenDto>("dbo.sp_ReporteOrigen", 2002));

        Assert.Equal("FLYER", fila.Origen);
        Assert.Equal(500m, fila.MontoAceptado);
        Assert.Equal(200m, fila.Cobrado);
    }

    [Fact]
    public async Task MotivosDePerdida_AgrupaConSuMonto()
    {
        var cotizacion = await Bd.NuevaCotizacionAsync();   // 650 + 100
        await Bd.RechazarCotizacionAsync(cotizacion, "PRECIO");
        await EjecutarAsync(
            "UPDATE dbo.Cotizacion SET FechaRespuesta = '20030505' WHERE Id = @cotizacion", new { cotizacion });

        var fila = Assert.Single(await ReporteAsync<MotivoPerdidaDto>("dbo.sp_ReporteMotivosPerdida", 2003));

        Assert.Equal("PRECIO", fila.Motivo);
        Assert.Equal(750m, fila.Monto);
        Assert.Equal(100m, fila.PctCantidad);
    }

    [Fact]
    public async Task Tiempos_CalculaLosDiasDeRespuesta()
    {
        var cotizacion = await Bd.NuevaCotizacionAsync();
        await Bd.RechazarCotizacionAsync(cotizacion);
        await EjecutarAsync(
            "UPDATE dbo.Cotizacion SET FechaEnvio = '20050101', FechaRespuesta = '20050108' WHERE Id = @cotizacion",
            new { cotizacion });

        var filas = await ReporteAsync<TiempoDto>("dbo.sp_ReporteTiempos", 2005);

        Assert.Equal(3, filas.Count);
        var respuesta = filas.Single(f => f.Metrica == "RESPUESTA");
        Assert.Equal(1, respuesta.Casos);
        Assert.Equal(7m, respuesta.Promedio);
    }

    [Fact]
    public async Task Resumen_SumaSoloLoDelPeriodo()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);
        var pago = await Bd.RegistrarPagoAsync(proyecto, 150m);
        await EjecutarAsync("UPDATE dbo.Pago SET Fecha = '20040601' WHERE Id = @id", new { id = (int)pago.PagoId });

        var fila = Assert.Single(await ReporteAsync<ResumenPeriodoDto>("dbo.sp_ReporteResumen", 2004));

        Assert.Equal(150m, fila.Cobrado);
        Assert.Equal(0m, fila.Aceptado);
        Assert.True(fila.PorCobrarHoy >= 350m);
    }
}
