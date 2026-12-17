using System.Text.Json;
using Dapper;
using FreelanceOps.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

namespace FreelanceOps.Tests.Integracion;

[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class ManejoErroresSqlTests
{
    private static async Task<(int status, string mensaje)> PasarPorManejador(Exception ex)
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        Assert.True(await handler.TryHandleAsync(ctx, ex, CancellationToken.None));

        ctx.Response.Body.Position = 0;
        using var doc = await JsonDocument.ParseAsync(ctx.Response.Body);
        return (ctx.Response.StatusCode, doc.RootElement.GetProperty("mensaje").GetString()!);
    }

    [Fact]
    public async Task ViolacionDeFk_Error547_Responde400SinFiltrarDetalles()
    {
        var cot = await Bd.NuevaCotizacionAsync();

        // Detalle con un ServicioId que no existe -> viola la FK
        using var cn = Bd.Conectar();
        var ex = await Assert.ThrowsAsync<SqlException>(() => cn.ExecuteAsync(
            """
            INSERT dbo.CotizacionDetalle (CotizacionId, ServicioId, Descripcion, PrecioUnitario)
            VALUES (@cot, 999999, N'x', 10)
            """, new { cot }));
        Assert.Equal(547, ex.Number);

        var (status, mensaje) = await PasarPorManejador(ex);

        Assert.Equal(400, status);
        Assert.DoesNotContain("FK_", mensaje);
        Assert.DoesNotContain("dbo.", mensaje);
    }

    [Fact]
    public async Task ViolacionDeUnique_Error2627_Responde409()
    {
        var cot = await Bd.NuevaCotizacionAsync();
        await Bd.AceptarCotizacionAsync(cot);   // ya creó el proyecto de esta cotización
        var clienteId = await Bd.EscalarAsync<int>("SELECT ClienteId FROM dbo.Cotizacion WHERE Id = @cot", new { cot });

        // Segundo proyecto para la misma cotización -> viola UNIQUE(CotizacionId)
        using var cn = Bd.Conectar();
        var ex = await Assert.ThrowsAsync<SqlException>(() => cn.ExecuteAsync(
            "INSERT dbo.Proyecto (CotizacionId, ClienteId, Nombre, MontoTotal) VALUES (@cot, @clienteId, N'x', 10)",
            new { cot, clienteId }));
        Assert.Equal(2627, ex.Number);

        var (status, _) = await PasarPorManejador(ex);

        Assert.Equal(409, status);
    }
}