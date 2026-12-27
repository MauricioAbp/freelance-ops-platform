using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;

namespace FreelanceOps.Tests;

public class ProspectoServiceTests
{
    private static (ProspectoService svc, FreelanceOpsContext db) Crear()
    {
        var db = TestHelpers.CrearContexto();
        return (new ProspectoService(db), db);
    }

    private static ProspectoGuardarDto Dto(string nombre = "Lucía", int? servicio = null) =>
        new(nombre, null, "999999999", null, null, "REDES", null, servicio, 800m);

    [Fact]
    public async Task Crear_QuedaEnNuevoYNoApareceEntreLosClientes()
    {
        var (svc, db) = Crear();

        var p = await svc.CrearAsync(Dto());

        Assert.Equal("NUEVO", p.Etapa);
        Assert.Single(await svc.ListarAsync(null, null));
        Assert.Empty(await new ClienteService(db).ListarAsync(null));
    }

    [Fact]
    public async Task Crear_ServicioInexistente_Lanza()
    {
        var (svc, _) = Crear();

        await Assert.ThrowsAsync<ArgumentException>(() => svc.CrearAsync(Dto(servicio: 999)));
    }

    [Fact]
    public async Task Convertir_PasaAClientes()
    {
        var (svc, db) = Crear();
        var p = await svc.CrearAsync(Dto());

        Assert.True(await svc.ConvertirAsync(p.Id));

        Assert.Single(await new ClienteService(db).ListarAsync(null));
        Assert.Null(await svc.ObtenerAsync(p.Id));
        Assert.NotNull(db.Clientes.Single().FechaConversion);
        Assert.False(await svc.ConvertirAsync(p.Id));
    }

    [Fact]
    public async Task Descartar_GuardaElMotivoYCierraSeguimientos()
    {
        var (svc, db) = Crear();
        var p = await svc.CrearAsync(Dto());
        db.Actividades.Add(new Actividad
        {
            ClienteId = p.Id, Tipo = "NOTA", Nota = "x",
            ProximaAccionFecha = DateOnly.FromDateTime(DateTime.Today), ProximaAccion = "Llamar"
        });
        await db.SaveChangesAsync();

        await svc.DescartarAsync(p.Id, "Sin presupuesto");

        Assert.Empty(await svc.ListarAsync(null, null));
        Assert.Equal("Sin presupuesto", Assert.Single(await svc.ListarAsync("descartado", null)).MotivoDescarte);
        Assert.True(db.Actividades.Single().Completada);
    }

    [Fact]
    public async Task Descartar_ConCotizacionEnviada_Lanza()
    {
        var (svc, db) = Crear();
        var p = await svc.CrearAsync(Dto());
        db.Cotizacions.Add(new Cotizacion { ClienteId = p.Id, Estado = "ENVIADA" });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => svc.DescartarAsync(p.Id, "x"));
    }

    [Fact]
    public async Task CambiarEtapa_ReactivaUnDescartado()
    {
        var (svc, _) = Crear();
        var p = await svc.CrearAsync(Dto());
        await svc.DescartarAsync(p.Id, "No respondió");

        Assert.True(await svc.CambiarEtapaAsync(p.Id, "CONTACTADO"));

        var r = await svc.ObtenerAsync(p.Id);
        Assert.Equal("CONTACTADO", r!.Etapa);
        Assert.Null(r.MotivoDescarte);
    }

    [Fact]
    public async Task Cotizar_AUnDescartado_Lanza()
    {
        var (svc, db) = Crear();
        var p = await svc.CrearAsync(Dto());
        await svc.DescartarAsync(p.Id, "No respondió");
        var cotizaciones = new CotizacionService(db, TestHelpers.CrearFactory());
        var dto = new CotizacionCrearDto(p.Id, 0, null, [new CotizacionItemDto(null, "Web", 1, 500)]);

        await Assert.ThrowsAsync<ArgumentException>(() => cotizaciones.CrearAsync(dto));
    }
}
