using System.Security.Claims;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FreelanceOps.Api.Services;

public class AuthService(FreelanceOpsContext db, IConfiguration config)
{
    private static readonly PasswordHasher<Usuario> Hasher = new();

    private static string Normalizar(string nombre) => nombre.Trim().ToLowerInvariant();

    // null = usuario o contraseña incorrectos (no se dice cuál)
    public async Task<LoginResultadoDto?> LoginAsync(LoginDto dto)
    {
        var nombre = Normalizar(dto.Usuario);
        var u = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(x => x.NombreUsuario == nombre);

        if (u is null || Hasher.VerifyHashedPassword(u, u.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
            return null;

        var expira = DateTime.UtcNow.AddHours(config.GetValue("Jwt:Horas", 8));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtConfig.Emisor,
            Audience = JwtConfig.Audiencia,
            Subject = new ClaimsIdentity([new Claim("sub", u.Id.ToString()), new Claim("name", u.NombreUsuario)]),
            Expires = expira,
            SigningCredentials = new SigningCredentials(JwtConfig.ObtenerClave(config), SecurityAlgorithms.HmacSha256)
        });

        return new LoginResultadoDto(token, expira, u.NombreUsuario);
    }

    // Crea el usuario o cambia su contraseña. true = era nuevo. Solo se usa desde la consola
    public async Task<bool> GuardarUsuarioAsync(string nombre, string password)
    {
        var limpio = Normalizar(nombre);
        if (limpio.Length is < 3 or > 50)
            throw new ArgumentException("El usuario debe tener entre 3 y 50 caracteres.");
        if (password.Length is < 10 or > 200)
            throw new ArgumentException("La contraseña debe tener entre 10 y 200 caracteres.");

        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.NombreUsuario == limpio);
        var nuevo = u is null;
        if (u is null)
        {
            u = new Usuario { NombreUsuario = limpio };
            db.Usuarios.Add(u);
        }

        u.PasswordHash = Hasher.HashPassword(u, password);
        await db.SaveChangesAsync();
        return nuevo;
    }
}
