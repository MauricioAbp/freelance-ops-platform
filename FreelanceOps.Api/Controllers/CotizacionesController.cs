using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CotizacionCompletaDto>> Obtener(int id)
    {
        var c = await service.ObtenerAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, CotizacionEditarDto dto) =>
        await service.EditarAsync(id, dto) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id) =>
        await service.EliminarAsync(id) ? NoContent() : NotFound();

    [HttpPost("{id:int}/aceptar")]
    public async Task<IActionResult> Aceptar(int id, AceptarCotizacionDto dto)
    {
        var proyectoId = await service.AceptarAsync(id, dto);
        return Ok(new { proyectoId });
    }

    // El cuerpo es opcional: sin él se envía con la fecha de validez que ya tiene la cotización
    [HttpPost("{id:int}/enviar")]
    public async Task<ActionResult<EnviarCotizacionResultadoDto>> Enviar(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EnviarCotizacionDto? dto) =>
        Ok(await service.EnviarAsync(id, dto?.FechaValidez, dto?.SeguimientoDias));

    [HttpPost("{id:int}/rechazar")]
    public async Task<IActionResult> Rechazar(int id, RechazarCotizacionDto dto)
    {
        await service.RechazarAsync(id, dto);
        return NoContent();
    }

    // Pasa a VENCIDA las enviadas fuera de fecha. Se puede llamar a diario o al abrir la pantalla
    [HttpPost("vencer")]
    public async Task<IActionResult> Vencer() =>
        Ok(new { vencidas = await service.MarcarVencidasAsync() });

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
