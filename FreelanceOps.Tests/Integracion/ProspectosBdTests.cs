using Dapper;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class ProspectosBdTests
{
    private static async Task<int> CotizacionDeProspectoAsync()
    {
        var cotizacion = await Bd.NuevaCotizacionAsync();
        using var cn = Bd.Conectar();
        await cn.ExecuteAsync(
            "UPDATE dbo.Cliente SET Etapa = 'INTERESADO' WHERE Id = (SELECT ClienteId FROM dbo.Cotizacion WHERE Id = @cotizacion)",
            new { cotizacion });
        return cotizacion;
    }

    private static async Task<string> EtapaAsync(int cotizacion) =>
        await Bd.EscalarAsync<string>(
            "SELECT Etapa FROM dbo.Cliente WHERE Id = @id", new { id = await Bd.ClienteDeAsync(cotizacion) });

    [Fact]
    public async Task AceptarCotizacion_ConvierteAlProspecto()
    {
        var cotizacion = await CotizacionDeProspectoAsync();

        await Bd.AceptarCotizacionAsync(cotizacion);

        Assert.Equal("CLIENTE", await EtapaAsync(cotizacion));
        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Cliente WHERE Id = @id AND FechaConversion IS NOT NULL",
            new { id = await Bd.ClienteDeAsync(cotizacion) }));
    }

    [Fact]
    public async Task RechazarCotizacion_NoCambiaLaEtapa()
    {
        var cotizacion = await CotizacionDeProspectoAsync();

        await Bd.RechazarCotizacionAsync(cotizacion);

        Assert.Equal("INTERESADO", await EtapaAsync(cotizacion));
    }

    [Fact]
    public async Task DescartadoSinMotivo_ViolaCheck()
    {
        var cliente = await Bd.NuevoClienteAsync();
        using var cn = Bd.Conectar();

        var ex = await Assert.ThrowsAsync<SqlException>(() => cn.ExecuteAsync(
            "UPDATE dbo.Cliente SET Etapa = 'DESCARTADO' WHERE Id = @cliente", new { cliente }));

        Assert.Equal(547, ex.Number);
    }
}
