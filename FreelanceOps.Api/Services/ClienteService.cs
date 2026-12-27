using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class ClienteService(FreelanceOpsContext db)
{
    private static ClienteDto ToDto(Cliente c) =>
        new(c.Id, c.Nombre, c.Empresa, c.Telefono, c.Email, c.Rubro, c.Origen, c.Notas);

    public async Task<List<ClienteDto>> ListarAsync(string? buscar)
    {
        // Los prospectos se listan en /api/prospectos. Obtener por id sí los devuelve (ficha e historial)
        var q = db.Clientes.AsNoTracking().Where(c => c.Activo == true && c.Etapa == "CLIENTE");
        if (!string.IsNullOrWhiteSpace(buscar))
            q = q.Where(c => c.Nombre.Contains(buscar) || (c.Empresa != null && c.Empresa.Contains(buscar)));

        var lista = await q.OrderBy(c => c.Nombre).ToListAsync();
        return lista.Select(ToDto).ToList();
    }

    public async Task<ClienteDto?> ObtenerAsync(int id)
    {
        var c = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.Activo == true);
        return c is null ? null : ToDto(c);
    }

    public async Task<ClienteDto> CrearAsync(ClienteGuardarDto dto)
    {
        var c = new Cliente
        {
            Nombre = dto.Nombre, Empresa = dto.Empresa, Telefono = dto.Telefono,
            Email = dto.Email, Rubro = dto.Rubro, Origen = dto.Origen, Notas = dto.Notas,
            Activo = true
            
        };
        db.Clientes.Add(c);
        await db.SaveChangesAsync();
        return ToDto(c);
    }

    public async Task<bool> ActualizarAsync(int id, ClienteGuardarDto dto)
    {
        var c = await db.Clientes.FirstOrDefaultAsync(x => x.Id == id && x.Activo == true);
        if (c is null) return false;

        c.Nombre = dto.Nombre; c.Empresa = dto.Empresa; c.Telefono = dto.Telefono;
        c.Email = dto.Email; c.Rubro = dto.Rubro; c.Origen = dto.Origen; c.Notas = dto.Notas;
        await db.SaveChangesAsync();
        return true;
    }

    // Borrado lógico: el cliente tiene cotizaciones y pagos asociados
    public async Task<bool> DesactivarAsync(int id)
    {
        var c = await db.Clientes.FirstOrDefaultAsync(x => x.Id == id && x.Activo == true);
        if (c is null) return false;

        c.Activo = false;
        await db.SaveChangesAsync();
        return true;
    }
}