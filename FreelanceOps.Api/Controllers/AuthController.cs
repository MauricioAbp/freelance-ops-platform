using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FreelanceOps.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService service) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResultadoDto>> Login(LoginDto dto)
    {
        var r = await service.LoginAsync(dto);
        if (r is null)
            return Unauthorized(new { mensaje = "Usuario o contraseña incorrectos." });
        return Ok(r);
    }
}
