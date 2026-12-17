using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class ProyectoServiceTests
{
    private static async Task<(ProyectoService svc, int id)> Preparar(string estado)
    {
        var db = TestHelpers.CrearContexto();
        var p = new Proyecto
        {
            CotizacionId = 1, ClienteId = 1, Nombre = "Demo", MontoTotal = 500, Estado = estado
        };
        db.Proyectos.Add(p);
        await db.SaveChangesAsync();
        return (new ProyectoService(db, TestHelpers.CrearFactory()), p.Id);
    }

    [Fact]
    public async Task CambiarEstado_Inexistente_DevuelveFalse()
    {
        var (svc, _) = await Preparar("EN_DESARROLLO");
        Assert.False(await svc.CambiarEstadoAsync(999, "EN_REVISION"));
    }

    [Fact]
    public async Task CambiarEstado_Valido_DevuelveTrue()
    {
        var (svc, id) = await Preparar("EN_DESARROLLO");
        Assert.True(await svc.CambiarEstadoAsync(id, "EN_REVISION"));
    }

    [Theory]
    [InlineData("ENTREGADO")]
    [InlineData("CANCELADO")]
    public async Task CambiarEstado_ProyectoCerrado_LanzaArgumentException(string estadoActual)
    {
        var (svc, id) = await Preparar(estadoActual);
        await Assert.ThrowsAsync<ArgumentException>(() => svc.CambiarEstadoAsync(id, "EN_REVISION"));
    }
}