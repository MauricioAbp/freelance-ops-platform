using System.Data;
using Dapper;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class CotizacionService(FreelanceOpsContext db, DbConnectionFactory factory)
{
    // Dapper + vista
    public async Task<IEnumerable<CotizacionResumenDto>> ListarAsync(string? estado)
    {
        using var cn = factory.Create();
        const string sql = """
            SELECT Id, Codigo, Cliente, Empresa, Fecha, FechaValidez, Estado, Subtotal, Descuento, Total
            FROM dbo.vw_CotizacionesResumen
            WHERE (@Estado IS NULL OR Estado = @Estado)
            ORDER BY Fecha DESC, Id DESC
            """;
        return await cn.QueryAsync<CotizacionResumenDto>(sql, new { Estado = estado });
    }

    // EF Core: cabecera + detalle en una sola transacción
    public async Task<int> CrearAsync(CotizacionCrearDto dto)
    {
        if (!await db.Clientes.AnyAsync(c => c.Id == dto.ClienteId && c.Activo == true))
            throw new ArgumentException("El cliente no existe.");

        var ids = dto.Items.Where(i => i.ServicioId.HasValue).Select(i => i.ServicioId!.Value).Distinct().ToList();
        var servicios = await db.Servicios
            .Where(s => ids.Contains(s.Id) && s.Activo == true)
            .ToDictionaryAsync(s => s.Id);

        var cotizacion = new Cotizacion
        {
            ClienteId = dto.ClienteId,
            Descuento = dto.Descuento,
            Observaciones = dto.Observaciones
        };

        foreach (var item in dto.Items)
        {
            Servicio? s = null;
            if (item.ServicioId.HasValue && !servicios.TryGetValue(item.ServicioId.Value, out s))
                throw new ArgumentException($"El servicio {item.ServicioId} no existe.");

            var descripcion = item.Descripcion ?? s?.Nombre
                ?? throw new ArgumentException("Los ítems personalizados necesitan descripción.");
            var precio = item.PrecioUnitario ?? s?.PrecioBase
                ?? throw new ArgumentException("Los ítems personalizados necesitan precio.");

            cotizacion.CotizacionDetalles.Add(new CotizacionDetalle
            {
                ServicioId = item.ServicioId,
                Descripcion = descripcion,
                Cantidad = item.Cantidad,
                PrecioUnitario = precio
            });
        }

        db.Cotizacions.Add(cotizacion);
        await db.SaveChangesAsync();
        return cotizacion.Id;
    }

    // EF Core: recupera la cotización completa para construir el documento PDF.
    public async Task<CotizacionPdfDto?> ObtenerParaPdfAsync(int id)
    {
        var cotizacion = await db.Cotizacions
            .AsNoTracking()
            .Include(c => c.Cliente)
            .Include(c => c.CotizacionDetalles)
            .SingleOrDefaultAsync(c => c.Id == id);

        if (cotizacion is null)
            return null;

        var items = cotizacion.CotizacionDetalles
            .OrderBy(d => d.Id)
            .Select(d => new CotizacionPdfItemDto(
                d.Descripcion,
                d.Cantidad,
                d.PrecioUnitario))
            .ToList();

        return new CotizacionPdfDto(
            cotizacion.Id,
            cotizacion.Codigo ?? $"COT-{cotizacion.Id:D5}",
            cotizacion.Cliente.Nombre,
            cotizacion.Cliente.Empresa,
            cotizacion.Cliente.Email,
            cotizacion.Cliente.Telefono,
            cotizacion.Fecha,
            cotizacion.FechaValidez,
            cotizacion.Estado,
            cotizacion.Observaciones,
            cotizacion.Descuento,
            items);
    }

    // Dapper + SP con parámetro de salida
    public async Task<int> AceptarAsync(int id, AceptarCotizacionDto dto)
    {
        using var cn = factory.Create();
        var p = new DynamicParameters();
        p.Add("@CotizacionId", id);
        p.Add("@NombreProyecto", dto.NombreProyecto);
        p.Add("@FechaEntregaEstimada", dto.FechaEntregaEstimada?.Date, DbType.Date);
        p.Add("@ProyectoId", dbType: DbType.Int32, direction: ParameterDirection.Output);

        await cn.ExecuteAsync("dbo.sp_AceptarCotizacion", p, commandType: CommandType.StoredProcedure);
        return p.Get<int>("@ProyectoId");
    }
}
