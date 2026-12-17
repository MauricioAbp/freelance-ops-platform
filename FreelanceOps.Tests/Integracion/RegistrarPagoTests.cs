using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class RegistrarPagoTests
{
    private static async Task<int> ErrorAsync(Func<Task> accion)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(accion);
        return ex.Number;
    }

    private static Task<int> CantidadPagos(int proyectoId) =>
        Bd.EscalarAsync<int>("SELECT COUNT(*) FROM dbo.Pago WHERE ProyectoId = @proyectoId", new { proyectoId });

    [Fact]
    public async Task PagosParciales_AcumulanYBajanElSaldo()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);

        var r1 = await Bd.RegistrarPagoAsync(proyecto, 200m, concepto: "ADELANTO");
        Assert.Equal(200m, (decimal)r1.Pagado);
        Assert.Equal(300m, (decimal)r1.Saldo);

        var r2 = await Bd.RegistrarPagoAsync(proyecto, 300m, concepto: "FINAL");
        Assert.Equal(500m, (decimal)r2.Pagado);
        Assert.Equal(0m, (decimal)r2.Saldo);
    }

    [Fact]
    public async Task PagoMayorAlSaldo_Error50014_SinInsertar()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);

        Assert.Equal(50014, await ErrorAsync(() => Bd.RegistrarPagoAsync(proyecto, 600m)));
        Assert.Equal(0, await CantidadPagos(proyecto));
    }

    [Fact]
    public async Task ProyectoInexistente_Error50011() =>
        Assert.Equal(50011, await ErrorAsync(() => Bd.RegistrarPagoAsync(int.MaxValue, 10m)));

    [Fact]
    public async Task ProyectoCancelado_Error50012()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);
        await Bd.EscalarAsync<int>(
            "UPDATE dbo.Proyecto SET Estado = 'CANCELADO' WHERE Id = @proyecto; SELECT 1", new { proyecto });

        Assert.Equal(50012, await ErrorAsync(() => Bd.RegistrarPagoAsync(proyecto, 10m)));
    }

    [Fact]
    public async Task MontoCero_Error50013()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);
        Assert.Equal(50013, await ErrorAsync(() => Bd.RegistrarPagoAsync(proyecto, 0m)));
    }

    // Documenta un hallazgo: el CHECK de la tabla lanza el error 547, que NO es >= 50000,
    // así que GlobalExceptionHandler lo respondería como 500 en vez de 400.
    [Fact]
    public async Task MetodoInvalido_ViolaCheck_Error547()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);

        Assert.Equal(547, await ErrorAsync(() => Bd.RegistrarPagoAsync(proyecto, 10m, metodo: "BITCOIN")));
        Assert.Equal(0, await CantidadPagos(proyecto));
    }

    [Fact]
    public async Task DosPagosSimultaneosPorElSaldoCompleto_SoloUnoPasa()
    {
        for (var i = 0; i < 5; i++)
        {
            var proyecto = await Bd.NuevoProyectoAsync(100m);

            var resultados = await Task.WhenAll(
                Bd.CapturarAsync(() => Bd.RegistrarPagoAsync(proyecto, 100m)),
                Bd.CapturarAsync(() => Bd.RegistrarPagoAsync(proyecto, 100m)));

            Assert.Single(resultados, r => r is null);
            Assert.Single(resultados, r => r is { Number: 50014 });
            Assert.Equal(100m, await Bd.EscalarAsync<decimal>(
                "SELECT SUM(Monto) FROM dbo.Pago WHERE ProyectoId = @proyecto", new { proyecto }));
        }
    }
}