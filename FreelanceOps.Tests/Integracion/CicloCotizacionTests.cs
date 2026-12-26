using Dapper;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

// Ciclo de vida de la cotización: BORRADOR -> ENVIADA -> ACEPTADA / RECHAZADA / VENCIDA
[Collection("BD")]
[Trait("Categoria", "Integracion")]
public class CicloCotizacionTests
{
    private static async Task<int> ErrorAsync(Func<Task> accion)
    {
        var ex = await Assert.ThrowsAsync<SqlException>(accion);
        return ex.Number;   // se compara el número del THROW, no el texto
    }

    private static Task<string> EstadoAsync(int cot) =>
        Bd.EscalarAsync<string>("SELECT Estado FROM dbo.Cotizacion WHERE Id = @cot", new { cot });

    private static Task<int> BorradorAsync() => Bd.NuevaCotizacionAsync("BORRADOR");

    private static async Task<int> EnviadaAsync()
    {
        var cot = await BorradorAsync();
        await Bd.EnviarCotizacionAsync(cot);
        return cot;
    }

    // ---------- Enviar ----------

    [Fact]
    public async Task Enviar_Valida_PasaAEnviadaYGuardaFechaEnvio()
    {
        var cot = await BorradorAsync();

        await Bd.EnviarCotizacionAsync(cot);

        Assert.Equal("ENVIADA", await EstadoAsync(cot));
        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Cotizacion WHERE Id = @cot AND FechaEnvio IS NOT NULL", new { cot }));
    }

    [Fact]
    public async Task Enviar_ConNuevaFechaDeValidez_ReemplazaLaAnterior()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR", validaHasta: DateTime.Today.AddDays(-5));
        var nueva = DateTime.Today.AddDays(10);

        await Bd.EnviarCotizacionAsync(cot, nueva);

        Assert.Equal("ENVIADA", await EstadoAsync(cot));
        var guardada = await Bd.EscalarAsync<DateTime>(
            "SELECT FechaValidez FROM dbo.Cotizacion WHERE Id = @cot", new { cot });
        Assert.Equal(nueva.Date, guardada.Date);
    }

    [Fact]
    public async Task Enviar_NoExiste_Error50031() =>
        Assert.Equal(50031, await ErrorAsync(() => Bd.EnviarCotizacionAsync(int.MaxValue)));

    [Fact]
    public async Task Enviar_YaEnviada_Error50032()
    {
        var cot = await EnviadaAsync();
        Assert.Equal(50032, await ErrorAsync(() => Bd.EnviarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task Enviar_SinItems_Error50033()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR", precios: []);
        Assert.Equal(50033, await ErrorAsync(() => Bd.EnviarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task Enviar_TotalCero_Error50034()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR", descuento: 100, precios: [100m]);
        Assert.Equal(50034, await ErrorAsync(() => Bd.EnviarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task Enviar_ValidezPasada_Error50035_YSigueEnBorrador()
    {
        var cot = await Bd.NuevaCotizacionAsync("BORRADOR", validaHasta: DateTime.Today.AddDays(-1));

        Assert.Equal(50035, await ErrorAsync(() => Bd.EnviarCotizacionAsync(cot)));
        Assert.Equal("BORRADOR", await EstadoAsync(cot));
    }

    // ---------- Rechazar ----------

    [Fact]
    public async Task Rechazar_Valida_GuardaMotivoNotaYFechaRespuesta()
    {
        var cot = await EnviadaAsync();

        await Bd.RechazarCotizacionAsync(cot, "PRECIO", "Pidió algo más barato");

        Assert.Equal("RECHAZADA", await EstadoAsync(cot));
        Assert.Equal("PRECIO", await Bd.EscalarAsync<string>(
            "SELECT MotivoRechazo FROM dbo.Cotizacion WHERE Id = @cot", new { cot }));
        Assert.Equal("Pidió algo más barato", await Bd.EscalarAsync<string>(
            "SELECT NotaRespuesta FROM dbo.Cotizacion WHERE Id = @cot", new { cot }));
        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Cotizacion WHERE Id = @cot AND FechaRespuesta IS NOT NULL", new { cot }));
    }

    [Fact]
    public async Task Rechazar_NoExiste_Error50041() =>
        Assert.Equal(50041, await ErrorAsync(() => Bd.RechazarCotizacionAsync(int.MaxValue)));

    [Fact]
    public async Task Rechazar_EnBorrador_Error50042()
    {
        var cot = await BorradorAsync();
        Assert.Equal(50042, await ErrorAsync(() => Bd.RechazarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task Rechazar_DosVeces_Error50042()
    {
        var cot = await EnviadaAsync();
        await Bd.RechazarCotizacionAsync(cot);

        Assert.Equal(50042, await ErrorAsync(() => Bd.RechazarCotizacionAsync(cot)));
    }

    [Fact]
    public async Task Rechazar_MotivoInvalido_Error50043_YSigueEnviada()
    {
        var cot = await EnviadaAsync();

        Assert.Equal(50043, await ErrorAsync(() => Bd.RechazarCotizacionAsync(cot, "XYZ")));
        Assert.Equal("ENVIADA", await EstadoAsync(cot));
    }

    [Fact]
    public async Task Rechazar_SinMotivo_Error50043()
    {
        var cot = await EnviadaAsync();
        Assert.Equal(50043, await ErrorAsync(() => Bd.RechazarCotizacionAsync(cot, motivo: null)));
    }

    // ---------- Aceptar (cambios de la fase 1) ----------

    [Fact]
    public async Task Aceptar_DesdeBorrador_TambienRegistraFechaEnvio()
    {
        var cot = await BorradorAsync();

        await Bd.AceptarCotizacionAsync(cot);

        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Cotizacion WHERE Id = @cot AND FechaEnvio IS NOT NULL", new { cot }));
    }

    [Fact]
    public async Task Aceptar_DespuesDeEnviar_ConservaLaFechaDeEnvioOriginal()
    {
        var cot = await EnviadaAsync();
        var antes = await Bd.EscalarAsync<DateTime>(
            "SELECT FechaEnvio FROM dbo.Cotizacion WHERE Id = @cot", new { cot });

        await Bd.AceptarCotizacionAsync(cot);

        var despues = await Bd.EscalarAsync<DateTime>(
            "SELECT FechaEnvio FROM dbo.Cotizacion WHERE Id = @cot", new { cot });
        Assert.Equal(antes, despues);
    }

    [Fact]
    public async Task AceptarYRechazarSimultaneos_SoloUnoGana()
    {
        for (var i = 0; i < 3; i++)
        {
            var cot = await EnviadaAsync();

            var resultados = await Task.WhenAll(
                Bd.CapturarAsync(() => Bd.AceptarCotizacionAsync(cot)),
                Bd.CapturarAsync(() => Bd.RechazarCotizacionAsync(cot)));

            Assert.Single(resultados, r => r is null);                          // una funcionó
            Assert.Single(resultados, r => r is { Number: 50002 or 50042 });    // la otra vio el estado final

            var estado = await EstadoAsync(cot);
            Assert.Contains(estado, new[] { "ACEPTADA", "RECHAZADA" });
            Assert.Equal(estado == "ACEPTADA" ? 1 : 0, await Bd.EscalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.Proyecto WHERE CotizacionId = @cot", new { cot }));
        }
    }

    // ---------- Vencer ----------

    [Fact]
    public async Task Vencer_SoloPasaLasEnviadasConValidezPasada()
    {
        var vencida = await EnviadaAsync();
        var vigente = await EnviadaAsync();
        var borradorViejo = await Bd.NuevaCotizacionAsync("BORRADOR", validaHasta: DateTime.Today.AddDays(-3));

        using (var cn = Bd.Conectar())
            await cn.ExecuteAsync(
                "UPDATE dbo.Cotizacion SET FechaValidez = DATEADD(DAY, -1, CAST(GETDATE() AS DATE)) WHERE Id = @vencida",
                new { vencida });

        var cambiadas = await Bd.MarcarVencidasAsync();

        Assert.True(cambiadas >= 1);
        Assert.Equal("VENCIDA", await EstadoAsync(vencida));
        Assert.Equal("ENVIADA", await EstadoAsync(vigente));
        Assert.Equal("BORRADOR", await EstadoAsync(borradorViejo));
    }

    // ---------- Vistas ----------

    public sealed record FilaConversion(
        int Enviadas, int Aceptadas, int Rechazadas, int Vencidas, int Abiertas, decimal? TasaPct);

    private static async Task<FilaConversion> ConversionDelMesAsync()
    {
        using var cn = Bd.Conectar();
        var fila = await cn.QuerySingleOrDefaultAsync<FilaConversion>(
            """
            SELECT Enviadas, Aceptadas, Rechazadas, Vencidas, Abiertas, TasaPct
            FROM dbo.vw_TasaConversion
            WHERE Anio = YEAR(GETDATE()) AND Mes = MONTH(GETDATE())
            """);
        return fila ?? new FilaConversion(0, 0, 0, 0, 0, null);
    }

    [Fact]
    public async Task TasaConversion_CuentaSoloLasEnviadas_YUsaLasResueltasComoBase()
    {
        // La base de pruebas es compartida: se mide la diferencia antes/después, no el valor absoluto
        var antes = await ConversionDelMesAsync();

        var aceptada = await EnviadaAsync();
        await Bd.AceptarCotizacionAsync(aceptada);

        var rechazada = await EnviadaAsync();
        await Bd.RechazarCotizacionAsync(rechazada);

        var vencida = await EnviadaAsync();
        using (var cn = Bd.Conectar())
            await cn.ExecuteAsync(
                "UPDATE dbo.Cotizacion SET FechaValidez = DATEADD(DAY, -1, CAST(GETDATE() AS DATE)) WHERE Id = @vencida",
                new { vencida });
        await Bd.MarcarVencidasAsync();

        await EnviadaAsync();                                   // queda abierta
        await BorradorAsync();                                  // un borrador no cuenta como enviado
        await Bd.AceptarCotizacionAsync(await BorradorAsync()); // aceptada directo desde BORRADOR: cuenta como enviada

        var despues = await ConversionDelMesAsync();

        Assert.Equal(5, despues.Enviadas - antes.Enviadas);
        Assert.Equal(2, despues.Aceptadas - antes.Aceptadas);
        Assert.Equal(1, despues.Rechazadas - antes.Rechazadas);
        Assert.Equal(1, despues.Vencidas - antes.Vencidas);
        Assert.Equal(1, despues.Abiertas - antes.Abiertas);

        var resueltas = despues.Aceptadas + despues.Rechazadas + despues.Vencidas;
        var esperada = Math.Round(100m * despues.Aceptadas / resueltas, 2, MidpointRounding.AwayFromZero);
        Assert.Equal((decimal?)esperada, despues.TasaPct);
    }

    [Fact]
    public async Task Resumen_MuestraFechaEnvioMotivoYFechaRespuesta()
    {
        var cot = await EnviadaAsync();
        await Bd.RechazarCotizacionAsync(cot, "COMPETENCIA");

        Assert.Equal("COMPETENCIA", await Bd.EscalarAsync<string>(
            "SELECT MotivoRechazo FROM dbo.vw_CotizacionesResumen WHERE Id = @cot", new { cot }));
        Assert.Equal(1, await Bd.EscalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.vw_CotizacionesResumen WHERE Id = @cot AND FechaEnvio IS NOT NULL AND FechaRespuesta IS NOT NULL",
            new { cot }));
    }
}
