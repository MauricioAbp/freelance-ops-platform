using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace FreelanceOps.Api.Services;

public static class JwtConfig
{
    public const string Emisor = "FreelanceOps";
    public const string Audiencia = "FreelanceOps.Web";

    // La clave no va en el repositorio: user-secrets en local, variable Jwt__Key en producción
    public static SymmetricSecurityKey ObtenerClave(IConfiguration config)
    {
        var clave = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(clave) || Encoding.UTF8.GetByteCount(clave) < 32)
            throw new InvalidOperationException(
                "Falta Jwt:Key (mínimo 32 caracteres). Configúrala con: dotnet user-secrets set \"Jwt:Key\" \"...\" --project FreelanceOps.Api");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
    }
}
