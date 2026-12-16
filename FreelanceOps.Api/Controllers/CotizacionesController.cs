using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/cotizaciones")]
public class CotizacionesController(
    CotizacionService service,
    CotizacionPdfService pdfService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CotizacionResumenDto>>> Listar([FromQuery] string? estado) =>
        Ok(await service.ListarAsync(estado));

    [HttpPost]
    public async Task<IActionResult> Crear(CotizacionCrearDto dto)
    {
        var id = await service.CrearAsync(dto);
        return Created($"api/cotizaciones/{id}", new { id });
    }

    [HttpPost("{id:int}/aceptar")]
    public async Task<IActionResult> Aceptar(int id, AceptarCotizacionDto dto)
    {
        var proyectoId = await service.AceptarAsync(id, dto);
        return Ok(new { proyectoId });
    }

    [HttpGet("{id:int}/pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> DescargarPdf(int id)
    {
        var cotizacion = await service.ObtenerParaPdfAsync(id);

        if (cotizacion is null)
            return NotFound();

        var pdf = pdfService.Generar(cotizacion);

        return File(
            pdf,
            "application/pdf",
            $"cotizacion-{cotizacion.Codigo}.pdf");
    }
}
