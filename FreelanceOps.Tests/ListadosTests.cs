using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class ListadosTests
{
    [Fact]
    public async Task Servicios_SoloActivos_ServiciosPrimeroYPorPrecio()
    {
        var db = TestHelpers.CrearContexto();
        db.Servicios.AddRange(
            new Servicio { Nombre = "Dominio", Tipo = "EXTRA", PrecioBase = 100, Activo = true },
            new Servicio { Nombre = "Tienda", Tipo = "SERVICIO", PrecioBase = 1300, Activo = true },
            new Servicio { Nombre = "Landing", Tipo = "SERVICIO", PrecioBase = 350, Activo = true },
            new Servicio { Nombre = "Viejo", Tipo = "SERVICIO", PrecioBase = 50, Activo = false });
        await db.SaveChangesAsync();

        var lista = await new ServicioService(db).ListarAsync();

        Assert.Equal(new[] { "Landing", "Tienda", "Dominio" }, lista.Select(s => s.Nombre));
    }

    [Fact]
    public async Task VencimientosPendientes_ExcluyeRenovadosYOrdenaPorFecha()
    {
        var db = TestHelpers.CrearContexto();
        db.Vencimientos.AddRange(
            new Vencimiento { ProyectoId = 1, Tipo = "HOSTING", Descripcion = "tarde", FechaVencimiento = new DateOnly(2027, 3, 1) },
            new Vencimiento { ProyectoId = 1, Tipo = "DOMINIO", Descripcion = "renovado", FechaVencimiento = new DateOnly(2027, 1, 1), Renovado = true },
            new Vencimiento { ProyectoId = 1, Tipo = "DOMINIO", Descripcion = "pronto", FechaVencimiento = new DateOnly(2027, 2, 1) });
        await db.SaveChangesAsync();

        var lista = await new VencimientoService(db, TestHelpers.CrearFactory()).ListarPendientesAsync();

        Assert.Equal(new[] { "pronto", "tarde" }, lista.Select(v => v.Descripcion));
    }
}