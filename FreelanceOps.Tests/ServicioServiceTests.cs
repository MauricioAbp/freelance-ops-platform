using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class ServicioServiceTests
{
    private static ServicioService Crear() => new(TestHelpers.CrearContexto());

    private static ServicioGuardarDto Dto(string nombre = "Landing", decimal precio = 350) =>
        new(nombre, null, "SERVICIO", precio);

    [Fact]
    public async Task Crear_GuardaActivoYSinEspacios()
    {
        var svc = Crear();

        var s = await svc.CrearAsync(Dto("  Landing  "));

        Assert.True(s.Activo);
        Assert.Equal("Landing", s.Nombre);
    }

    [Fact]
    public async Task Crear_NombreRepetido_Lanza()
    {
        var svc = Crear();
        await svc.CrearAsync(Dto());

        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto()));
    }

    [Fact]
    public async Task Actualizar_ConSuMismoNombre_CambiaElPrecio()
    {
        var svc = Crear();
        var s = await svc.CrearAsync(Dto());

        Assert.True(await svc.ActualizarAsync(s.Id, Dto(precio: 400)));
        Assert.Equal(400m, (await svc.ObtenerAsync(s.Id))!.PrecioBase);
    }

    [Fact]
    public async Task Desactivar_LoOcultaDelListadoNormal()
    {
        var svc = Crear();
        var s = await svc.CrearAsync(Dto());

        await svc.CambiarActivoAsync(s.Id, false);

        Assert.Empty(await svc.ListarAsync());
        Assert.Single(await svc.ListarAsync(incluirInactivos: true));
    }
}
