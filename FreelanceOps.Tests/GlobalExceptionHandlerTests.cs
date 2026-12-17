using System.Text.Json;
using FreelanceOps.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace FreelanceOps.Tests;

public class GlobalExceptionHandlerTests
{
    private static async Task<(int status, string mensaje)> Ejecutar(Exception ex)
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        var manejado = await handler.TryHandleAsync(ctx, ex, CancellationToken.None);
        Assert.True(manejado);

        ctx.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
        return (ctx.Response.StatusCode, doc.RootElement.GetProperty("mensaje").GetString()!);
    }

    [Fact]
    public async Task ArgumentException_Responde400ConSuMensaje()
    {
        var (status, mensaje) = await Ejecutar(new ArgumentException("Tipo inválido"));

        Assert.Equal(400, status);
        Assert.Equal("Tipo inválido", mensaje);
    }

    [Fact]
    public async Task ErrorInesperado_Responde500SinFiltrarDetalles()
    {
        var (status, mensaje) = await Ejecutar(new InvalidOperationException("detalle interno secreto"));

        Assert.Equal(500, status);
        Assert.Equal("Error interno del servidor.", mensaje);
        Assert.DoesNotContain("secreto", mensaje);
    }
}