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

    // InMemory distingue mayúsculas y SQL Server (con su collation por defecto) no:
    // por eso las búsquedas de estas pruebas respetan las mayúsculas.
    private static async Task<ClienteService> ClientesDePruebaAsync()
    {
        var db = TestHelpers.CrearContexto();
        db.Clientes.AddRange(
            new Cliente { Nombre = "Carla", Empresa = "Bodega Norte", Activo = true },
            new Cliente { Nombre = "Ana", Empresa = null, Activo = true },
            new Cliente { Nombre = "Bruno", Empresa = "Constructora Andina", Activo = true },
            new Cliente { Nombre = "Andrea", Empresa = "Bodega Sur", Activo = false });
        await db.SaveChangesAsync();
        return new ClienteService(db);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Clientes_SinBusqueda_SoloActivosOrdenadosPorNombre(string? buscar)
    {
        var svc = await ClientesDePruebaAsync();

        var lista = await svc.ListarAsync(buscar);

        Assert.Equal(new[] { "Ana", "Bruno", "Carla" }, lista.Select(c => c.Nombre));
    }

    [Theory]
    [InlineData("run", "Bruno")]      // coincide en el nombre
    [InlineData("Andina", "Bruno")]   // coincide en la empresa
    [InlineData("Bodega", "Carla")]   // la otra bodega está desactivada
    public async Task Clientes_Busqueda_CoincideEnNombreOEmpresaSoloEntreActivos(string buscar, string esperado)
    {
        var svc = await ClientesDePruebaAsync();

        var lista = await svc.ListarAsync(buscar);

        Assert.Equal(esperado, Assert.Single(lista).Nombre);
    }

    [Fact]
    public async Task Clientes_BusquedaSinCoincidencias_DevuelveListaVacia()
    {
        var svc = await ClientesDePruebaAsync();

        Assert.Empty(await svc.ListarAsync("zzz"));
    }
}
