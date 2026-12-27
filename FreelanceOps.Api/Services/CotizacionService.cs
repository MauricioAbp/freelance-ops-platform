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
            SELECT Id, Codigo, Cliente, Empresa, Fecha, FechaValidez, Estado, Subtotal, Descuento, Total,
                   FechaEnvio, FechaRespuesta, MotivoRechazo
            FROM dbo.vw_CotizacionesResumen
            WHERE (@Estado IS NULL OR Estado = @Estado)
            ORDER BY Fecha DESC, Id DESC
            """;
        return await cn.QueryAsync<CotizacionResumenDto>(sql, new { Estado = estado });
    }

    // EF Core: cabecera + detalle en una sola transacción
    public async Task<int> CrearAsync(CotizacionCrearDto dto)
    {
        // Se puede cotizar a clientes y a prospectos, pero no a descartados
        var etapa = await db.Clientes
            .Where(c => c.Id == dto.ClienteId && c.Activo == true)
            .Select(c => c.Etapa)
            .FirstOrDefaultAsync();
        if (etapa is null)
            throw new ArgumentException("El cliente no existe.");
        if (etapa == "DESCARTADO")
            throw new ArgumentException("El prospecto está descartado. Reactívalo antes de cotizar.");

        var cotizacion = new Cotizacion
        {
            ClienteId = dto.ClienteId,
            Descuento = dto.Descuento,
            Observaciones = dto.Observaciones
        };

        foreach (var detalle in await ConstruirDetallesAsync(dto.Items, []))
            cotizacion.CotizacionDetalles.Add(detalle);

        db.Cotizacions.Add(cotizacion);
        await db.SaveChangesAsync();
        return cotizacion.Id;
    }

    public async Task<CotizacionCompletaDto?> ObtenerAsync(int id)
    {
        var c = await db.Cotizacions
            .AsNoTracking()
            .Include(x => x.CotizacionDetalles)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (c is null) return null;

        return new CotizacionCompletaDto(
            c.Id, c.ClienteId, c.Estado, c.Fecha, c.FechaValidez, c.Descuento, c.Observaciones,
            c.CotizacionDetalles
                .OrderBy(d => d.Id)
                .Select(d => new CotizacionDetalleItemDto(d.ServicioId, d.Descripcion, d.Cantidad, d.PrecioUnitario))
                .ToList());
    }

    // Solo borradores: lo que ya se envió al cliente no se reescribe. false = no existe
    public async Task<bool> EditarAsync(int id, CotizacionEditarDto dto)
    {
        var c = await db.Cotizacions
            .Include(x => x.CotizacionDetalles)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (c is null) return false;
        if (c.Estado != "BORRADOR")
            throw new ArgumentException("Solo se pueden editar cotizaciones en BORRADOR.");
        if (dto.FechaValidez is { } validez && validez < DateOnly.FromDateTime(DateTime.Today))
            throw new ArgumentException("La fecha de validez no puede ser pasada.");

        var yaUsados = c.CotizacionDetalles
            .Where(d => d.ServicioId.HasValue)
            .Select(d => d.ServicioId!.Value)
            .ToList();
        var nuevos = await ConstruirDetallesAsync(dto.Items, yaUsados);

        db.CotizacionDetalles.RemoveRange(c.CotizacionDetalles.ToList());
        foreach (var detalle in nuevos)
            c.CotizacionDetalles.Add(detalle);

        c.Descuento = dto.Descuento;
        c.Observaciones = dto.Observaciones;
        c.FechaValidez = dto.FechaValidez ?? c.FechaValidez;

        // Fuerza el UPDATE de la cabecera para que se compruebe que sigue en BORRADOR
        db.Entry(c).Property(x => x.Estado).IsModified = true;

        await db.SaveChangesAsync();
        return true;
    }

    // Solo borradores. Las actividades ligadas se conservan en el historial del cliente
    public async Task<bool> EliminarAsync(int id)
    {
        var c = await db.Cotizacions
            .Include(x => x.CotizacionDetalles)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (c is null) return false;
        if (c.Estado != "BORRADOR")
            throw new ArgumentException("Solo se pueden eliminar cotizaciones en BORRADOR.");

        var actividades = await db.Actividades.Where(a => a.CotizacionId == id).ToListAsync();
        foreach (var a in actividades)
            a.CotizacionId = null;

        db.CotizacionDetalles.RemoveRange(c.CotizacionDetalles.ToList());
        db.Cotizacions.Remove(c);
        await db.SaveChangesAsync();
        return true;
    }

    // yaUsados: servicios desactivados que la cotización ya tenía y puede conservar
    private async Task<List<CotizacionDetalle>> ConstruirDetallesAsync(
        List<CotizacionItemDto> items, List<int> yaUsados)
    {
        var ids = items.Where(i => i.ServicioId.HasValue).Select(i => i.ServicioId!.Value).Distinct().ToList();
        var servicios = await db.Servicios
            .Where(s => ids.Contains(s.Id) && (s.Activo || yaUsados.Contains(s.Id)))
            .ToDictionaryAsync(s => s.Id);

        var detalles = new List<CotizacionDetalle>();
        foreach (var item in items)
        {
            Servicio? s = null;
            if (item.ServicioId.HasValue && !servicios.TryGetValue(item.ServicioId.Value, out s))
                throw new ArgumentException($"El servicio {item.ServicioId} no existe.");

            var descripcion = item.Descripcion ?? s?.Nombre
                ?? throw new ArgumentException("Los ítems personalizados necesitan descripción.");
            var precio = item.PrecioUnitario ?? s?.PrecioBase
                ?? throw new ArgumentException("Los ítems personalizados necesitan precio.");

            detalles.Add(new CotizacionDetalle
            {
                ServicioId = item.ServicioId,
                Descripcion = descripcion,
                Cantidad = item.Cantidad,
                PrecioUnitario = precio
            });
        }
        return detalles;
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

    // Dapper + SP: BORRADOR -> ENVIADA (opcionalmente renueva la fecha de validez)
    public async Task<EnviarCotizacionResultadoDto> EnviarAsync(int id, DateTime? fechaValidez, int? seguimientoDias = null)
    {
        using var cn = factory.Create();
        var p = new DynamicParameters();
        p.Add("@CotizacionId", id);
        p.Add("@FechaValidez", fechaValidez?.Date, DbType.Date);
        p.Add("@SeguimientoDias", seguimientoDias, DbType.Int32);

        return await cn.QuerySingleAsync<EnviarCotizacionResultadoDto>(
            "dbo.sp_EnviarCotizacion", p, commandType: CommandType.StoredProcedure);
    }

    // Dapper + SP: ENVIADA -> RECHAZADA con motivo. Las reglas (estado, motivo válido) las valida el SP
    public async Task RechazarAsync(int id, RechazarCotizacionDto dto)
    {
        using var cn = factory.Create();
        var p = new DynamicParameters();
        p.Add("@CotizacionId", id);
        p.Add("@Motivo", dto.Motivo, DbType.AnsiString, size: 20);
        p.Add("@Nota", dto.Nota, DbType.String, size: 300);

        await cn.ExecuteAsync("dbo.sp_RechazarCotizacion", p, commandType: CommandType.StoredProcedure);
    }

    // Dapper + SP: pasa a VENCIDA las ENVIADAS con la validez pasada; devuelve cuántas cambió
    public async Task<int> MarcarVencidasAsync()
    {
        using var cn = factory.Create();
        return await cn.ExecuteScalarAsync<int>(
            "dbo.sp_MarcarCotizacionesVencidas", commandType: CommandType.StoredProcedure);
    }
}
