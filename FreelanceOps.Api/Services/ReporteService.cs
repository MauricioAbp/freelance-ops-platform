using Dapper;
using System.Data;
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

    public Task<IEnumerable<EmbudoEtapaDto>> EmbudoAsync(DateOnly? desde, DateOnly? hasta) =>
        PorPeriodoAsync<EmbudoEtapaDto>("dbo.sp_ReporteEmbudo", desde, hasta);

    public Task<IEnumerable<OrigenDto>> RendimientoPorOrigenAsync(DateOnly? desde, DateOnly? hasta) =>
        PorPeriodoAsync<OrigenDto>("dbo.sp_ReporteOrigen", desde, hasta);

    public Task<IEnumerable<MotivoPerdidaDto>> MotivosDePerdidaAsync(DateOnly? desde, DateOnly? hasta) =>
        PorPeriodoAsync<MotivoPerdidaDto>("dbo.sp_ReporteMotivosPerdida", desde, hasta);

    public Task<IEnumerable<TiempoDto>> TiemposAsync(DateOnly? desde, DateOnly? hasta) =>
        PorPeriodoAsync<TiempoDto>("dbo.sp_ReporteTiempos", desde, hasta);

    public async Task<ResumenPeriodoDto> ResumenAsync(DateOnly? desde, DateOnly? hasta) =>
        (await PorPeriodoAsync<ResumenPeriodoDto>("dbo.sp_ReporteResumen", desde, hasta)).Single();

    // Todos los reportes por periodo reciben @Desde y @Hasta (inclusive, ambos opcionales)
    private async Task<IEnumerable<T>> PorPeriodoAsync<T>(string procedimiento, DateOnly? desde, DateOnly? hasta)
    {
        if (desde > hasta)
            throw new ArgumentException("La fecha inicial no puede ser posterior a la final.");
        if (desde?.Year is < 2000 or > 2100 || hasta?.Year is < 2000 or > 2100)
            throw new ArgumentException("Las fechas deben estar entre 2000 y 2100.");

        var p = new DynamicParameters();
        p.Add("@Desde", desde?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        p.Add("@Hasta", hasta?.ToDateTime(TimeOnly.MinValue), DbType.Date);

        using var cn = factory.Create();
        return await cn.QueryAsync<T>(procedimiento, p, commandType: CommandType.StoredProcedure);
    }

    private static void ValidarAnio(int? anio)
    {
        if (anio is < 2000 or > 2100)
            throw new ArgumentException("El año debe estar entre 2000 y 2100.");
    }
}