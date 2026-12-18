using System.Data;
using Dapper;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class VencimientoService(FreelanceOpsContext db, DbConnectionFactory factory)
{
    // Los mismos valores que el CHECK CK_Venc_Tipo de la base de datos
    private static readonly string[] TiposValidos = ["DOMINIO", "HOSTING", "OTRO"];

    // Dapper + SP (lectura)
    public async Task<IEnumerable<VencimientoProximoDto>> ListarProximosAsync(int dias)
    {
        if (dias < 0 || dias > 3650)
            throw new ArgumentException("Los días deben estar entre 0 y 3650.");

        using var cn = factory.Create();

        return await cn.QueryAsync<VencimientoProximoDto>(
            "dbo.sp_ProximosVencimientos",
            new { Dias = dias },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<VencimientoDto?> ObtenerAsync(int id)
    {
        // AsNoTracking: solo se lee, EF no necesita vigilar cambios
        var v = await db.Vencimientos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return v is null ? null : ADto(v);
    }

        // Pendientes de renovar, con su id, del más cercano al más lejano
    public async Task<List<VencimientoDto>> ListarPendientesAsync()
    {
        var lista = await db.Vencimientos
            .AsNoTracking()
            .Where(v => !v.Renovado)
            .OrderBy(v => v.FechaVencimiento)
            .ToListAsync();
        return lista.Select(ADto).ToList();
    }

    public async Task<VencimientoDto> CrearAsync(CrearVencimientoDto dto)
    {
        var tipo = NormalizarTipo(dto.Tipo);

        var estado = await db.Proyectos
            .Where(p => p.Id == dto.ProyectoId)
            .Select(p => p.Estado)
            .FirstOrDefaultAsync();

        if (estado is null)
            throw new ArgumentException("El proyecto no existe.");
        if (estado == "CANCELADO")
            throw new ArgumentException("No se pueden registrar vencimientos en un proyecto cancelado.");

        var v = new Vencimiento
        {
            ProyectoId = dto.ProyectoId,
            Tipo = tipo,
            Descripcion = dto.Descripcion.Trim(),
            FechaVencimiento = dto.FechaVencimiento!.Value,
            Monto = dto.Monto,
            PagaCliente = dto.PagaCliente,
            Renovado = false
        };

        db.Vencimientos.Add(v);          // aún no toca la base de datos
        await db.SaveChangesAsync();     // aquí se ejecuta el INSERT y se llena v.Id
        return ADto(v);
    }

    public async Task<VencimientoDto?> ActualizarAsync(int id, ActualizarVencimientoDto dto)
    {
        // Sin AsNoTracking: EF recuerda los valores originales
        var v = await db.Vencimientos.FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return null;

        v.Tipo = NormalizarTipo(dto.Tipo);
        v.Descripcion = dto.Descripcion.Trim();
        v.FechaVencimiento = dto.FechaVencimiento!.Value;
        v.Monto = dto.Monto;
        v.PagaCliente = dto.PagaCliente!.Value;
        v.Renovado = dto.Renovado!.Value;

        await db.SaveChangesAsync();     // UPDATE solo de las columnas que cambiaron
        return ADto(v);
    }

    private static string NormalizarTipo(string tipo)
    {
        var t = tipo.Trim().ToUpperInvariant();
        if (!TiposValidos.Contains(t))
            throw new ArgumentException("El tipo debe ser DOMINIO, HOSTING u OTRO.");
        return t;
    }

    private static VencimientoDto ADto(Vencimiento v) => new(
        v.Id, v.ProyectoId, v.Tipo, v.Descripcion, v.FechaVencimiento,
        v.Monto, v.PagaCliente, v.Renovado);
}
