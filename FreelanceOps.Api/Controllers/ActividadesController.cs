using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/actividades")]
public class ActividadesController(ActividadService service) : ControllerBase
{
    // dias=0: lo de hoy y lo atrasado. clienteId es opcional.
    [HttpGet("pendientes")]
    public async Task<ActionResult<List<SeguimientoPendienteDto>>> ListarPendientes(
        [FromQuery] int dias = 0, [FromQuery] int? clienteId = null) =>
        Ok(await service.ListarPendientesAsync(dias, clienteId));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ActividadDto>> Obtener(int id)
    {
        var a = await service.ObtenerAsync(id);
        return a is null ? NotFound() : Ok(a);
    }

    [HttpPost]
    public async Task<ActionResult<ActividadDto>> Crear(CrearActividadDto dto)
    {
        var a = await service.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = a.Id }, a);
    }

    [HttpPut("{id:int}/completar")]
    public async Task<IActionResult> Completar(int id) =>
        await service.CompletarAsync(id) ? NoContent() : NotFound();

    // Ruta absoluta (empieza con /): cuelga de clientes aunque el controlador sea de actividades
    [HttpGet("/api/clientes/{clienteId:int}/historial")]
    public async Task<ActionResult<List<HistorialItemDto>>> Historial(int clienteId, [FromQuery] int limite = 200)
    {
        var h = await service.HistorialAsync(clienteId, limite);
        return h is null ? NotFound() : Ok(h);
    }
}
