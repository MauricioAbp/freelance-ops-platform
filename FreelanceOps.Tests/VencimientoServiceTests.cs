using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class VencimientoServiceTests
{
    private static (VencimientoService svc, FreelanceOpsContext db) Crear()
    {
        var db = TestHelpers.CrearContexto();
        return (new VencimientoService(db, TestHelpers.CrearFactory()), db);
    }

    private static async Task<int> SembrarProyecto(FreelanceOpsContext db, string estado = "EN_DESARROLLO")
    {
        var p = new Proyecto
        {
            CotizacionId = 1, ClienteId = 1, Nombre = "Web Demo",
            MontoTotal = 650, Estado = estado
        };
        db.Proyectos.Add(p);
        await db.SaveChangesAsync();
        return p.Id;
    }

    private static CrearVencimientoDto Dto(int proyectoId, string tipo = "DOMINIO") =>
        new(proyectoId, tipo, "  demo.com  ", new DateOnly(2027, 1, 15), 60m, true);

    [Fact]
    public async Task Crear_Valido_GuardaConTipoNormalizadoYSinRenovar()
    {
        var (svc, db) = Crear();
        var proyectoId = await SembrarProyecto(db);

        var r = await svc.CrearAsync(Dto(proyectoId, " dominio "));

        Assert.True(r.Id > 0);
        Assert.Equal("DOMINIO", r.Tipo);
        Assert.Equal("demo.com", r.Descripcion);   // Trim aplicado
        Assert.False(r.Renovado);
        Assert.Equal(1, db.Vencimientos.Count());
    }

    [Fact]
    public async Task Crear_ProyectoInexistente_LanzaArgumentException()
    {
        var (svc, _) = Crear();

        var ex = await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(999)));
        Assert.Contains("no existe", ex.Message);
    }

    [Fact]
    public async Task Crear_ProyectoCancelado_LanzaArgumentException()
    {
        var (svc, db) = Crear();
        var proyectoId = await SembrarProyecto(db, "CANCELADO");

        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(proyectoId)));
        Assert.Empty(db.Vencimientos);
    }

    [Theory]
    [InlineData("xx")]
    [InlineData("")]
    [InlineData("string")]
    public async Task Crear_TipoInvalido_LanzaArgumentException(string tipo)
    {
        var (svc, db) = Crear();
        var proyectoId = await SembrarProyecto(db);

        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(proyectoId, tipo)));
    }

    [Fact]
    public async Task Actualizar_Inexistente_DevuelveNull()
    {
        var (svc, _) = Crear();
        var dto = new ActualizarVencimientoDto("HOSTING", "x", new DateOnly(2027, 1, 1), null, true, false);

        Assert.Null(await svc.ActualizarAsync(123, dto));
    }

    [Fact]
    public async Task Actualizar_Valido_CambiaCamposYMarcaRenovado()
    {
        var (svc, db) = Crear();
        var proyectoId = await SembrarProyecto(db);
        var creado = await svc.CrearAsync(Dto(proyectoId));

        var dto = new ActualizarVencimientoDto(
            "HOSTING", "Hosting anual", new DateOnly(2028, 1, 15), 250m, false, true);
        var r = await svc.ActualizarAsync(creado.Id, dto);

        Assert.NotNull(r);
        Assert.Equal("HOSTING", r!.Tipo);
        Assert.Equal(250m, r.Monto);
        Assert.False(r.PagaCliente);
        Assert.True(r.Renovado);
        Assert.Equal(proyectoId, r.ProyectoId);   // el proyecto no cambia
    }

    [Fact]
    public async Task Actualizar_TipoInvalido_LanzaArgumentException()
    {
        var (svc, db) = Crear();
        var proyectoId = await SembrarProyecto(db);
        var creado = await svc.CrearAsync(Dto(proyectoId));

        var dto = new ActualizarVencimientoDto("xx", "x", new DateOnly(2027, 1, 1), null, true, false);
        await Assert.ThrowsAsync<ArgumentException>(() => svc.ActualizarAsync(creado.Id, dto));
    }
}