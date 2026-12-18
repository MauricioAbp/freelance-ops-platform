using FreelanceOps.Api.Data;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class ServicioService(FreelanceOpsContext db)
{
    // Solo servicios activos: primero los servicios, luego los extras; dentro de cada grupo, por precio
    public async Task<List<ServicioDto>> ListarAsync() =>
        await db.Servicios
            .AsNoTracking()
            .Where(s => s.Activo == true)
            .OrderByDescending(s => s.Tipo)
            .ThenBy(s => s.PrecioBase)
            .Select(s => new ServicioDto(s.Id, s.Nombre, s.Descripcion, s.Tipo, s.PrecioBase))
            .ToListAsync();
}