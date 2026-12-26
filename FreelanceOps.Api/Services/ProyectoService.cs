using System.Data;
using Dapper;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class ProyectoService(FreelanceOpsContext db, DbConnectionFactory factory)
{
    private const string BaseSql = """
        SELECT p.Id, p.Nombre, cl.Nombre AS Cliente, p.Estado, p.MontoTotal,
               ISNULL(pg.Pagado, 0) AS Pagado,
               p.MontoTotal - ISNULL(pg.Pagado, 0) AS Saldo,
               p.FechaInicio, p.FechaEntregaEstimada, p.FechaEntrega, p.UrlProduccion
        FROM dbo.Proyecto p
        JOIN dbo.Cliente cl ON cl.Id = p.ClienteId
        OUTER APPLY (SELECT SUM(Monto) AS Pagado FROM dbo.Pago WHERE ProyectoId = p.Id AND FechaAnulacion IS NULL) pg
        """;

    // Dapper: consulta con JOIN + OUTER APPLY
    public async Task<IEnumerable<ProyectoResumenDto>> ListarAsync(string? estado)
    {
        using var cn = factory.Create();
        var sql = BaseSql + " WHERE (@Estado IS NULL OR p.Estado = @Estado) ORDER BY p.FechaInicio DESC, p.Id DESC";
        return await cn.QueryAsync<ProyectoResumenDto>(sql, new { Estado = estado });
    }

    public async Task<ProyectoResumenDto?> ObtenerAsync(int id)
    {
        using var cn = factory.Create();
        return await cn.QuerySingleOrDefaultAsync<ProyectoResumenDto>(BaseSql + " WHERE p.Id = @Id", new { Id = id });
    }

    // Dapper + vista
    public async Task<IEnumerable<SaldoPendienteDto>> SaldosPendientesAsync()
    {
        using var cn = factory.Create();
        return await cn.QueryAsync<SaldoPendienteDto>(
            "SELECT * FROM dbo.vw_SaldosPendientes ORDER BY Saldo DESC");
    }

    // EF Core: cambio simple de estado
    public async Task<bool> CambiarEstadoAsync(int id, string nuevoEstado)
    {
        var p = await db.Proyectos.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return false;

        if (p.Estado is "ENTREGADO" or "CANCELADO")
            throw new ArgumentException("El proyecto ya está entregado o cancelado.");

        p.Estado = nuevoEstado;
        await db.SaveChangesAsync();
        return true;
    }

    // Dapper + SP (inicia el mantenimiento gratis)
    public async Task EntregarAsync(int id, EntregarProyectoDto dto)
    {
        using var cn = factory.Create();
        var p = new DynamicParameters();
        p.Add("@ProyectoId", id);
        p.Add("@UrlProduccion", dto.UrlProduccion);
        p.Add("@FechaEntrega", dto.FechaEntrega?.Date, DbType.Date);
        p.Add("@MesesGratis", dto.MesesGratis);
        p.Add("@CuotaMensual", dto.CuotaMensual, DbType.Decimal);

        await cn.ExecuteAsync("dbo.sp_EntregarProyecto", p, commandType: CommandType.StoredProcedure);
    }

    // Dapper + SP que devuelve un result set (PagoId, MontoTotal, Pagado, Saldo)
    public async Task<PagoResultadoDto> RegistrarPagoAsync(int proyectoId, RegistrarPagoDto dto)
    {
        using var cn = factory.Create();
        var p = new DynamicParameters();
        p.Add("@ProyectoId", proyectoId);
        p.Add("@Monto", dto.Monto, DbType.Decimal);
        p.Add("@Metodo", dto.Metodo);
        p.Add("@Concepto", dto.Concepto);
        p.Add("@Fecha", dto.Fecha?.Date, DbType.Date);
        p.Add("@Nota", dto.Nota);

        return await cn.QuerySingleAsync<PagoResultadoDto>(
            "dbo.sp_RegistrarPago", p, commandType: CommandType.StoredProcedure);
    }

    // Dapper + SP: el pago no se borra, queda anulado y deja de contar en saldos e ingresos
    public async Task<PagoResultadoDto> AnularPagoAsync(int proyectoId, int pagoId, AnularPagoDto dto)
    {
        using var cn = factory.Create();
        return await cn.QuerySingleAsync<PagoResultadoDto>(
            "dbo.sp_AnularPago",
            new { ProyectoId = proyectoId, PagoId = pagoId, dto.Motivo },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<PagoDto>> ListarPagosAsync(int proyectoId)
    {
        using var cn = factory.Create();
        return await cn.QueryAsync<PagoDto>(
            """
            SELECT Id, Fecha, Monto, Metodo, Concepto, Nota, FechaAnulacion, MotivoAnulacion
            FROM dbo.Pago
            WHERE ProyectoId = @Id
            ORDER BY Fecha, Id
            """,
            new { Id = proyectoId });
    }
}