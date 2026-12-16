using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/cotizaciones")]
public class CotizacionesController(CotizacionService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CotizacionResumenDto>>> Listar([FromQuery] string? estado) =>
        Ok(await service.ListarAsync(estado));

    [HttpPost]
    public async Task<IActionResult> Crear(CotizacionCrearDto dto)
    {
        try
        {
            var id = await service.CrearAsync(dto);
            return Created($"api/cotizaciones/{id}", new { id });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("{id:int}/aceptar")]
    public async Task<IActionResult> Aceptar(int id, AceptarCotizacionDto dto)
    {
        try
        {
            var proyectoId = await service.AceptarAsync(id, dto);
            return Ok(new { proyectoId });
        }
        catch (SqlException ex) when (ex.Number >= 50000) // errores lanzados con THROW en el SP
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}