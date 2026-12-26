using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/servicios")]
public class ServiciosController(ServicioService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ServicioDto>>> Listar([FromQuery] bool incluirInactivos = false) =>
        Ok(await service.ListarAsync(incluirInactivos));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServicioDto>> Obtener(int id)
    {
        var s = await service.ObtenerAsync(id);
        return s is null ? NotFound() : Ok(s);
    }

    [HttpPost]
    public async Task<ActionResult<ServicioDto>> Crear(ServicioGuardarDto dto)
    {
        var s = await service.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = s.Id }, s);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, ServicioGuardarDto dto) =>
        await service.ActualizarAsync(id, dto) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id) =>
        await service.CambiarActivoAsync(id, false) ? NoContent() : NotFound();

    [HttpPost("{id:int}/activar")]
    public async Task<IActionResult> Activar(int id) =>
        await service.CambiarActivoAsync(id, true) ? NoContent() : NotFound();
}
