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
}