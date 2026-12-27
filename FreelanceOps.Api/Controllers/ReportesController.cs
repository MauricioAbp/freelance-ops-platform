using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/reportes")]
public class ReportesController(ReporteService service) : ControllerBase
{
    [HttpGet("ingresos-por-mes")]
    public async Task<ActionResult<IEnumerable<IngresoMensualDto>>> IngresosPorMes([FromQuery] int? anio) =>
        Ok(await service.IngresosPorMesAsync(anio));

    [HttpGet("ventas-por-servicio")]
    public async Task<ActionResult<IEnumerable<VentaPorServicioDto>>> VentasPorServicio() =>
        Ok(await service.VentasPorServicioAsync());

    [HttpGet("tasa-conversion")]
    public async Task<ActionResult<IEnumerable<TasaConversionDto>>> TasaConversion([FromQuery] int? anio) =>
        Ok(await service.TasaConversionAsync(anio));

    [HttpGet("embudo-prospectos")]
    public async Task<ActionResult<IEnumerable<EmbudoEtapaDto>>> Embudo(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await service.EmbudoAsync(desde, hasta));

    [HttpGet("rendimiento-origen")]
    public async Task<ActionResult<IEnumerable<OrigenDto>>> RendimientoPorOrigen(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await service.RendimientoPorOrigenAsync(desde, hasta));

    [HttpGet("motivos-perdida")]
    public async Task<ActionResult<IEnumerable<MotivoPerdidaDto>>> MotivosDePerdida(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await service.MotivosDePerdidaAsync(desde, hasta));

    [HttpGet("tiempos")]
    public async Task<ActionResult<IEnumerable<TiempoDto>>> Tiempos(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await service.TiemposAsync(desde, hasta));

    [HttpGet("resumen")]
    public async Task<ActionResult<ResumenPeriodoDto>> Resumen(
        [FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta) =>
        Ok(await service.ResumenAsync(desde, hasta));
}
