using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/clientes")]
public class ClientesController(ClienteService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ClienteDto>>> Listar([FromQuery] string? buscar) =>
        Ok(await service.ListarAsync(buscar));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClienteDto>> Obtener(int id)
    {
        var c = await service.ObtenerAsync(id);
        return c is null ? NotFound() : Ok(c);
    }

    [HttpPost]
    public async Task<ActionResult<ClienteDto>> Crear(ClienteGuardarDto dto)
    {
        var c = await service.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = c.Id }, c);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, ClienteGuardarDto dto) =>
        await service.ActualizarAsync(id, dto) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id) =>
        await service.DesactivarAsync(id) ? NoContent() : NotFound();
}