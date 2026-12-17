using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Api.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception ex, CancellationToken ct)
    {
                // Errores de negocio: THROW 5xxxx de los SPs y validaciones de los servicios
        var (status, mensaje) = ex switch
        {
            SqlException s when s.Number >= 50000 => (StatusCodes.Status400BadRequest, s.Message),
            // 547: violación de FK o CHECK (ej. ClienteId o ServicioId que no existe)
            SqlException { Number: 547 }          => (StatusCodes.Status400BadRequest,
                "Los datos enviados no son válidos: revisa que los IDs referenciados existan."),
            // 2627 / 2601: violación de UNIQUE (ej. aceptar dos veces la misma cotización)
            SqlException { Number: 2627 or 2601 } => (StatusCodes.Status409Conflict,
                "Ya existe un registro con esos datos."),
            ArgumentException a                   => (StatusCodes.Status400BadRequest, a.Message),
            _                                     => (StatusCodes.Status500InternalServerError, "Error interno del servidor.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(ex, "Error no controlado en {Path}", context.Request.Path);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { mensaje }, ct);
        return true;
    }
}