using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/vencimientos")]
public class VencimientosController(VencimientoService service) : ControllerBase
{
        [HttpGet]
    public async Task<ActionResult<List<VencimientoDto>>> ListarPendientes() =>
        Ok(await service.ListarPendientesAsync());
        
    [HttpGet("proximos")]
    public async Task<ActionResult<IEnumerable<VencimientoProximoDto>>> ListarProximos(
        [FromQuery] int dias = 30)
    {
        var vencimientos = await service.ListarProximosAsync(dias);
        return Ok(vencimientos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VencimientoDto>> Obtener(int id)
    {
        var v = await service.ObtenerAsync(id);
        return v is null ? NotFound() : Ok(v);
    }

    [HttpPost]
    public async Task<ActionResult<VencimientoDto>> Crear(CrearVencimientoDto dto)
    {
        var v = await service.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = v.Id }, v);   // 201 + cabecera Location
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<VencimientoDto>> Actualizar(int id, ActualizarVencimientoDto dto)
    {
        var v = await service.ActualizarAsync(id, dto);
        return v is null ? NotFound() : Ok(v);
    }
}
