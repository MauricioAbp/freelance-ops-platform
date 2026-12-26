using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class CotizacionEdicionTests
{
    private static async Task<(CotizacionService svc, FreelanceOpsContext db, int id)> PrepararAsync(
        string estado = "BORRADOR")
    {
        var db = TestHelpers.CrearContexto();
        var c = new Cotizacion
        {
            ClienteId = 1,
            Estado = estado,
            FechaValidez = DateOnly.FromDateTime(DateTime.Today.AddDays(15)),
            CotizacionDetalles = { new CotizacionDetalle { Descripcion = "Viejo", Cantidad = 1, PrecioUnitario = 100 } }
        };
        db.Cotizacions.Add(c);
        await db.SaveChangesAsync();
        return (new CotizacionService(db, TestHelpers.CrearFactory()), db, c.Id);
    }

    private static CotizacionEditarDto Dto() =>
        new(10, "Nueva", null, [new CotizacionItemDto(null, "Nuevo", 2, 150)]);

    [Fact]
    public async Task Editar_Borrador_ReemplazaLosItems()
    {
        var (svc, db, id) = await PrepararAsync();

        Assert.True(await svc.EditarAsync(id, Dto()));

        var c = await svc.ObtenerAsync(id);
        Assert.Equal("Nuevo", Assert.Single(c!.Items).Descripcion);
        Assert.Equal(10m, c.Descuento);
        Assert.Single(db.CotizacionDetalles);
    }

    [Theory]
    [InlineData("ENVIADA")]
    [InlineData("ACEPTADA")]
    public async Task EditarOEliminar_NoBorrador_Lanza(string estado)
    {
        var (svc, db, id) = await PrepararAsync(estado);

        await Assert.ThrowsAsync<ArgumentException>(() => svc.EditarAsync(id, Dto()));
        await Assert.ThrowsAsync<ArgumentException>(() => svc.EliminarAsync(id));
        Assert.Single(db.Cotizacions);
    }

    [Fact]
    public async Task Eliminar_Borrador_ConservaLaActividadSinCotizacion()
    {
        var (svc, db, id) = await PrepararAsync();
        db.Actividades.Add(new Actividad { ClienteId = 1, CotizacionId = id, Tipo = "NOTA", Nota = "x" });
        await db.SaveChangesAsync();

        Assert.True(await svc.EliminarAsync(id));

        Assert.Empty(db.Cotizacions);
        Assert.Empty(db.CotizacionDetalles);
        Assert.Null(Assert.Single(db.Actividades).CotizacionId);
    }
}
