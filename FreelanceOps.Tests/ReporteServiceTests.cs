using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class ReporteServiceTests
{
    private static ReporteService Crear() => new(TestHelpers.CrearFactory());

    [Fact]
    public async Task Periodo_Invertido_Lanza() =>
        await Assert.ThrowsAsync<ArgumentException>(
            () => Crear().ResumenAsync(new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1)));

    [Fact]
    public async Task Periodo_FueraDeRango_Lanza() =>
        await Assert.ThrowsAsync<ArgumentException>(
            () => Crear().EmbudoAsync(new DateOnly(1999, 1, 1), null));
}
