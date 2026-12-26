using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/proyectos")]
public class ProyectosController(ProyectoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProyectoResumenDto>>> Listar([FromQuery] string? estado) =>
        Ok(await service.ListarAsync(estado));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProyectoResumenDto>> Obtener(int id)
    {
        var p = await service.ObtenerAsync(id);
        return p is null ? NotFound() : Ok(p);
    }

    [HttpGet("saldos-pendientes")]
    public async Task<ActionResult<IEnumerable<SaldoPendienteDto>>> SaldosPendientes() =>
        Ok(await service.SaldosPendientesAsync());

    [HttpPatch("{id:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoDto dto) =>
        await service.CambiarEstadoAsync(id, dto.Estado) ? NoContent() : NotFound();

    [HttpPost("{id:int}/entregar")]
    public async Task<ActionResult<ProyectoResumenDto>> Entregar(int id, EntregarProyectoDto dto)
    {
        await service.EntregarAsync(id, dto);
        return Ok(await service.ObtenerAsync(id));
    }

    [HttpGet("{id:int}/pagos")]
    public async Task<IActionResult> ListarPagos(int id)
    {
        if (await service.ObtenerAsync(id) is null) return NotFound();
        return Ok(await service.ListarPagosAsync(id));
    }

    [HttpPost("{id:int}/pagos")]
    public async Task<ActionResult<PagoResultadoDto>> RegistrarPago(int id, RegistrarPagoDto dto)
    {
        var r = await service.RegistrarPagoAsync(id, dto);
        return Created($"api/proyectos/{id}/pagos", r);
    }

    [HttpPost("{id:int}/pagos/{pagoId:int}/anular")]
    public async Task<ActionResult<PagoResultadoDto>> AnularPago(int id, int pagoId, AnularPagoDto dto) =>
        Ok(await service.AnularPagoAsync(id, pagoId, dto));
}