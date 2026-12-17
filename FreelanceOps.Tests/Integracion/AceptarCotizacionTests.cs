using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class AceptarCotizacionTests
{
    private static async Task<int> ErrorAsync(Func<Task> accion)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(accion);
        return ex.Number;   // se compara el número del THROW, no el texto (evita problemas de tildes)
    }

    [Fact]
    public async Task Valida_CreaProyectoConTotalMenosDescuentoYMarcaAceptada()
    {
        var cot = await Bd.NuevaCotizacionAsync(descuento: 50);   // 650 + 100 - 50

        var proyectoId = await Bd.AceptarCotizacionAsync(cot);

        Assert.Equal(700m, await Bd.EscalarAsync<decimal>(
            "SELECT MontoTotal FROM dbo.Proyecto WHERE Id = @proyectoId", new { proyectoId }));
        Assert.Equal("ACEPTADA", await Bd.EscalarAsync<string>(
            "SELECT Estado FROM dbo.Cotizacion WHERE Id = @cot", new { cot }));
        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Cotizacion WHERE Id = @cot AND FechaRespuesta IS NOT NULL", new { cot }));
    }

    [Fact]
    public async Task NoExiste_Error50001() =>
        Assert.Equal(50001, await ErrorAsync(() => Bd.AceptarCotizacionAsync(int.MaxValue)));

    [Fact]
    public async Task YaAceptada_Error50002()
    {
        var cot = await Bd.NuevaCotizacionAsync();
        await Bd.AceptarCotizacionAsync(cot);

        Assert.Equal(50002, await ErrorAsync(() => Bd.AceptarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task Rechazada_Error50002()
    {
        var cot = await Bd.NuevaCotizacionAsync(estado: "RECHAZADA");
        Assert.Equal(50002, await ErrorAsync(() => Bd.AceptarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task FechaValidezPasada_Error50003()
    {
        var cot = await Bd.NuevaCotizacionAsync(validaHasta: DateTime.Today.AddDays(-1));
        Assert.Equal(50003, await ErrorAsync(() => Bd.AceptarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task SinItems_Error50004()
    {
        var cot = await Bd.NuevaCotizacionAsync(precios: []);
        Assert.Equal(50004, await ErrorAsync(() => Bd.AceptarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task TotalCero_Error50005_YHaceRollback()
    {
        var cot = await Bd.NuevaCotizacionAsync(descuento: 100, precios: [100m]);

        Assert.Equal(50005, await ErrorAsync(() => Bd.AceptarCotizacionAsync(cot)));

        // El error ocurre antes del UPDATE/INSERT, y aun así la transacción no deja nada a medias
        Assert.Equal("ENVIADA", await Bd.EscalarAsync<string>(
            "SELECT Estado FROM dbo.Cotizacion WHERE Id = @cot", new { cot }));
        Assert.Equal(0, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Proyecto WHERE CotizacionId = @cot", new { cot }));
    }

    [Fact]
    public async Task DosAceptacionesSimultaneas_SoloUnaGana()
    {
        for (var i = 0; i < 5; i++)
        {
            var cot = await Bd.NuevaCotizacionAsync();

            var resultados = await Task.WhenAll(
                Bd.CapturarAsync(() => Bd.AceptarCotizacionAsync(cot)),
                Bd.CapturarAsync(() => Bd.AceptarCotizacionAsync(cot)));

            Assert.Single(resultados, r => r is null);                       // una funcionó
            Assert.Single(resultados, r => r is { Number: 50002 });          // la otra vio ACEPTADA
            Assert.Equal(1, await Bd.EscalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.Proyecto WHERE CotizacionId = @cot", new { cot }));
        }
    }
}