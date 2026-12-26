using Dapper;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.DTOs;

namespace FreelanceOps.Api.Services;

public class ReporteService(DbConnectionFactory factory)
{
    public async Task<IEnumerable<IngresoMensualDto>> IngresosPorMesAsync(int? anio)
    {
        ValidarAnio(anio);
        using var cn = factory.Create();

        return await cn.QueryAsync<IngresoMensualDto>(
            """
            SELECT Anio, Mes, CantidadPagos, Total
            FROM dbo.vw_IngresosPorMes
            WHERE @Anio IS NULL OR Anio = @Anio
            ORDER BY Anio, Mes
            """,
            new { Anio = anio });
    }

    public async Task<IEnumerable<VentaPorServicioDto>> VentasPorServicioAsync()
    {
        using var cn = factory.Create();

        return await cn.QueryAsync<VentaPorServicioDto>(
            """
            SELECT Servicio, VecesVendido, MontoVendido
            FROM dbo.vw_VentasPorServicio
            ORDER BY MontoVendido DESC
            """);
    }

    public async Task<IEnumerable<TasaConversionDto>> TasaConversionAsync(int? anio)
    {
        ValidarAnio(anio);
        using var cn = factory.Create();

        return await cn.QueryAsync<TasaConversionDto>(
            """
            SELECT Anio, Mes, Enviadas, Aceptadas, Rechazadas, Vencidas, Abiertas, TasaPct
            FROM dbo.vw_TasaConversion
            WHERE @Anio IS NULL OR Anio = @Anio
            ORDER BY Anio, Mes
            """,
            new { Anio = anio });
    }

    private static void ValidarAnio(int? anio)
    {
        if (anio is < 2000 or > 2100)
            throw new ArgumentException("El año debe estar entre 2000 y 2100.");
    }
}