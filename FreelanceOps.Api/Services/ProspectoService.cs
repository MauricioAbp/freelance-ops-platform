using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

// Los prospectos viven en la tabla Cliente: se distinguen por la etapa
public class ProspectoService(FreelanceOpsContext db)
{
    private static readonly string[] EtapasAbiertas = ["NUEVO", "CONTACTADO", "INTERESADO"];

    private static ProspectoDto ADto(Cliente c) => new(
        c.Id, c.Nombre, c.Empresa, c.Telefono, c.Email, c.Rubro, c.Origen, c.Notas,
        c.Etapa, c.ServicioInteresId, c.PresupuestoEstimado, c.MotivoDescarte, c.FechaRegistro);

    // Activos que todavía no son clientes
    private IQueryable<Cliente> Prospectos() => db.Clientes.Where(c => c.Activo && c.Etapa != "CLIENTE");

    // Sin etapa: solo los abiertos. Los descartados se piden con etapa=DESCARTADO
    public async Task<List<ProspectoDto>> ListarAsync(string? etapa, string? buscar)
    {
        var q = Prospectos().AsNoTracking();

        if (string.IsNullOrWhiteSpace(etapa))
            q = q.Where(c => EtapasAbiertas.Contains(c.Etapa));
        else
        {
            var e = etapa.Trim().ToUpperInvariant();
            if (e != "DESCARTADO" && !EtapasAbiertas.Contains(e))
                throw new ArgumentException("La etapa debe ser NUEVO, CONTACTADO, INTERESADO o DESCARTADO.");
            q = q.Where(c => c.Etapa == e);
        }

        if (!string.IsNullOrWhiteSpace(buscar))
            q = q.Where(c => c.Nombre.Contains(buscar) || (c.Empresa != null && c.Empresa.Contains(buscar)));

        var lista = await q.OrderByDescending(c => c.FechaRegistro).ThenByDescending(c => c.Id).ToListAsync();
        return lista.Select(ADto).ToList();
    }

    public async Task<ProspectoDto?> ObtenerAsync(int id)
    {
        var c = await Prospectos().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return c is null ? null : ADto(c);
    }

    public async Task<ProspectoDto> CrearAsync(ProspectoGuardarDto dto)
    {
        var c = new Cliente { Activo = true, Etapa = "NUEVO" };
        await AplicarAsync(c, dto);
        db.Clientes.Add(c);
        await db.SaveChangesAsync();
        return ADto(c);
    }

    public async Task<bool> ActualizarAsync(int id, ProspectoGuardarDto dto)
    {
        var c = await Prospectos().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return false;

        await AplicarAsync(c, dto);
        await db.SaveChangesAsync();
        return true;
    }

    // También sirve para reactivar a un descartado
    public async Task<bool> CambiarEtapaAsync(int id, string etapa)
    {
        if (!EtapasAbiertas.Contains(etapa))
            throw new ArgumentException("La etapa debe ser NUEVO, CONTACTADO o INTERESADO.");

        var c = await Prospectos().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return false;

        c.Etapa = etapa;
        c.MotivoDescarte = null;
        await db.SaveChangesAsync();
        return true;
    }

    // Conversión manual. La automática la hace sp_AceptarCotizacion
    public async Task<bool> ConvertirAsync(int id)
    {
        var c = await Prospectos().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return false;

        c.Etapa = "CLIENTE";
        c.MotivoDescarte = null;
        c.FechaConversion = DateTime.Now;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DescartarAsync(int id, string motivo)
    {
        var texto = motivo.Trim();
        if (texto.Length == 0)
            throw new ArgumentException("Indica el motivo del descarte.");

        var c = await Prospectos().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return false;

        if (await db.Cotizacions.AnyAsync(x => x.ClienteId == id && x.Estado == "ENVIADA"))
            throw new ArgumentException("Tiene una cotización enviada sin respuesta: recházala primero.");

        c.Etapa = "DESCARTADO";
        c.MotivoDescarte = texto;

        // Ya no hay a quién hacer seguimiento
        var pendientes = await db.Actividades
            .Where(a => a.ClienteId == id && !a.Completada && a.ProximaAccionFecha != null)
            .ToListAsync();
        foreach (var a in pendientes)
            a.Completada = true;

        await db.SaveChangesAsync();
        return true;
    }

    private async Task AplicarAsync(Cliente c, ProspectoGuardarDto dto)
    {
        var nombre = dto.Nombre.Trim();
        if (nombre.Length == 0)
            throw new ArgumentException("El nombre es obligatorio.");

        if (dto.ServicioInteresId is { } servicioId && servicioId != c.ServicioInteresId
            && !await db.Servicios.AnyAsync(s => s.Id == servicioId && s.Activo))
            throw new ArgumentException("El servicio de interés no existe o está desactivado.");

        c.Nombre = nombre;
        c.Empresa = dto.Empresa;
        c.Telefono = dto.Telefono;
        c.Email = dto.Email;
        c.Rubro = dto.Rubro;
        c.Origen = dto.Origen;
        c.Notas = dto.Notas;
        c.ServicioInteresId = dto.ServicioInteresId;
        c.PresupuestoEstimado = dto.PresupuestoEstimado;
    }
}
