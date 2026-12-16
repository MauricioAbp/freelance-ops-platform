using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/vencimientos")]
public class VencimientosController(VencimientoService service) : ControllerBase
{
    [HttpGet("proximos")]
    public async Task<ActionResult<IEnumerable<VencimientoProximoDto>>> ListarProximos(
        [FromQuery] int dias = 30)
    {
        var vencimientos = await service.ListarProximosAsync(dias);
        return Ok(vencimientos);
    }
}
