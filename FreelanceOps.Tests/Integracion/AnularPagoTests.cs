using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class AnularPagoTests
{
    private static async Task<decimal> AnularAsync(int proyectoId, int pagoId, string motivo = "Error de registro")
    {
        using var cn = Bd.Conectar();
        var r = await cn.QuerySingleAsync(
            "dbo.sp_AnularPago",
            new { ProyectoId = proyectoId, PagoId = pagoId, Motivo = motivo },
            commandType: CommandType.StoredProcedure);
        return (decimal)r.Saldo;
    }

    private static async Task<(int proyecto, int pago)> PagoCompletoAsync()
    {
        var proyecto = await Bd.NuevoProyectoAsync(500m);
        var r = await Bd.RegistrarPagoAsync(proyecto, 500m);
        return (proyecto, (int)r.PagoId);
    }

    private static async Task<int> ErrorAsync(Func<Task> accion) =>
        (await Assert.ThrowsAsync<SqlException>(accion)).Number;

    [Fact]
    public async Task Anular_DevuelveElSaldoYPermiteVolverAPagar()
    {
        var (proyecto, pago) = await PagoCompletoAsync();

        Assert.Equal(500m, await AnularAsync(proyecto, pago));

        var r = await Bd.RegistrarPagoAsync(proyecto, 500m);
        Assert.Equal(0m, (decimal)r.Saldo);
        Assert.Equal(2, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Pago WHERE ProyectoId = @proyecto", new { proyecto }));
    }

    [Fact]
    public async Task PagoAnulado_NoCuentaEnSaldosYSaleEnElHistorial()
    {
        var (proyecto, pago) = await PagoCompletoAsync();
        await AnularAsync(proyecto, pago);

        Assert.Equal(500m, await Bd.EscalarAsync<decimal>(
            "SELECT Saldo FROM dbo.vw_SaldosPendientes WHERE ProyectoId = @proyecto", new { proyecto }));
        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.vw_HistorialCliente WHERE Evento = 'PAGO_ANULADO' AND ReferenciaId = @pago",
            new { pago }));
    }

    [Fact]
    public async Task AnularDosVeces_Error50052()
    {
        var (proyecto, pago) = await PagoCompletoAsync();
        await AnularAsync(proyecto, pago);

        Assert.Equal(50052, await ErrorAsync(() => AnularAsync(proyecto, pago)));
    }

    [Fact]
    public async Task PagoDeOtroProyecto_Error50051()
    {
        var (_, pago) = await PagoCompletoAsync();
        var otro = await Bd.NuevoProyectoAsync(100m);

        Assert.Equal(50051, await ErrorAsync(() => AnularAsync(otro, pago)));
    }

    [Fact]
    public async Task SinMotivo_Error50053()
    {
        var (proyecto, pago) = await PagoCompletoAsync();

        Assert.Equal(50053, await ErrorAsync(() => AnularAsync(proyecto, pago, "   ")));
    }
}
