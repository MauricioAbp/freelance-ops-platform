using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/prospectos")]
public class ProspectosController(ProspectoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProspectoDto>>> Listar(
        [FromQuery] string? etapa, [FromQuery] string? buscar) =>
        Ok(await service.ListarAsync(etapa, buscar));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProspectoDto>> Obtener(int id)
    {
        var p = await service.ObtenerAsync(id);
        return p is null ? NotFound() : Ok(p);
    }

    [HttpPost]
    public async Task<ActionResult<ProspectoDto>> Crear(ProspectoGuardarDto dto)
    {
        var p = await service.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = p.Id }, p);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, ProspectoGuardarDto dto) =>
        await service.ActualizarAsync(id, dto) ? NoContent() : NotFound();

    [HttpPatch("{id:int}/etapa")]
    public async Task<IActionResult> CambiarEtapa(int id, CambiarEtapaDto dto) =>
        await service.CambiarEtapaAsync(id, dto.Etapa) ? NoContent() : NotFound();

    [HttpPost("{id:int}/convertir")]
    public async Task<IActionResult> Convertir(int id) =>
        await service.ConvertirAsync(id) ? NoContent() : NotFound();

    [HttpPost("{id:int}/descartar")]
    public async Task<IActionResult> Descartar(int id, DescartarProspectoDto dto) =>
        await service.DescartarAsync(id, dto.Motivo) ? NoContent() : NotFound();
}
