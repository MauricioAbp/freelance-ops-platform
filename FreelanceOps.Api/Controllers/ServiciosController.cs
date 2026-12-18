using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/servicios")]
public class ServiciosController(ServicioService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ServicioDto>>> Listar() => Ok(await service.ListarAsync());
}