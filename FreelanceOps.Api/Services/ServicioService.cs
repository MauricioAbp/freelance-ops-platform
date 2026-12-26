using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class ServicioService(FreelanceOpsContext db)
{
    private static ServicioDto ADto(Servicio s) =>
        new(s.Id, s.Nombre, s.Descripcion, s.Tipo, s.PrecioBase, s.Activo);

    // Primero los servicios, luego los extras; dentro de cada grupo, por precio
    public async Task<List<ServicioDto>> ListarAsync(bool incluirInactivos = false)
    {
        var lista = await db.Servicios
            .AsNoTracking()
            .Where(s => incluirInactivos || s.Activo)
            .OrderByDescending(s => s.Tipo)
            .ThenBy(s => s.PrecioBase)
            .ToListAsync();
        return lista.Select(ADto).ToList();
    }

    public async Task<ServicioDto?> ObtenerAsync(int id)
    {
        var s = await db.Servicios.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return s is null ? null : ADto(s);
    }

    public async Task<ServicioDto> CrearAsync(ServicioGuardarDto dto)
    {
        var s = new Servicio { Activo = true };
        await AplicarAsync(s, dto);
        db.Servicios.Add(s);
        await db.SaveChangesAsync();
        return ADto(s);
    }

    // Cambiar el precio no altera cotizaciones ya creadas: cada ítem guarda su propio precio
    public async Task<bool> ActualizarAsync(int id, ServicioGuardarDto dto)
    {
        var s = await db.Servicios.FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return false;

        await AplicarAsync(s, dto);
        await db.SaveChangesAsync();
        return true;
    }

    // Desactivar en vez de borrar: las cotizaciones antiguas siguen apuntando al servicio
    public async Task<bool> CambiarActivoAsync(int id, bool activo)
    {
        var s = await db.Servicios.FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return false;

        s.Activo = activo;
        await db.SaveChangesAsync();
        return true;
    }

    private async Task AplicarAsync(Servicio s, ServicioGuardarDto dto)
    {
        var nombre = dto.Nombre.Trim();
        if (nombre.Length == 0)
            throw new ArgumentException("El nombre es obligatorio.");
        if (await db.Servicios.AnyAsync(x => x.Id != s.Id && x.Nombre == nombre))
            throw new ArgumentException("Ya existe un servicio con ese nombre (puede estar desactivado).");

        s.Nombre = nombre;
        s.Descripcion = dto.Descripcion;
        s.Tipo = dto.Tipo;
        s.PrecioBase = dto.PrecioBase;
    }
}
