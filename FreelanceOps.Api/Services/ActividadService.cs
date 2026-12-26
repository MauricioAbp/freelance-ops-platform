using FreelanceOps.Api.Data;
using FreelanceOps.Api.Data.Entities;
using FreelanceOps.Api.DTOs;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Services;

public class ActividadService(FreelanceOpsContext db, DbConnectionFactory factory)
{
    // Los mismos valores que el CHECK CK_Actividad_Tipo de la base de datos
    private static readonly string[] TiposValidos = ["LLAMADA", "WHATSAPP", "CORREO", "REUNION", "NOTA"];

    private static ActividadDto ADto(Actividad a) => new(
        a.Id, a.ClienteId, a.CotizacionId, a.Tipo, a.Fecha, a.Nota,
        a.ProximaAccionFecha, a.ProximaAccion, a.Completada);

    public async Task<ActividadDto?> ObtenerAsync(int id)
    {
        var a = await db.Actividades.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return a is null ? null : ADto(a);
    }

    // EF para escribir: las reglas se validan aquí y el CHECK de la base de datos es la red de seguridad
    public async Task<ActividadDto> CrearAsync(CrearActividadDto dto)
    {
        var tipo = (dto.Tipo ?? "").Trim().ToUpperInvariant();
        if (!TiposValidos.Contains(tipo))
            throw new ArgumentException("El tipo debe ser LLAMADA, WHATSAPP, CORREO, REUNION o NOTA.");

        var nota = (dto.Nota ?? "").Trim();
        if (nota.Length == 0)
            throw new ArgumentException("La nota es obligatoria.");

        var accion = dto.ProximaAccion?.Trim();
        if (string.IsNullOrEmpty(accion)) accion = null;
        if ((dto.ProximaAccionFecha is null) != (accion is null))
            throw new ArgumentException("La próxima acción necesita fecha y descripción, o ninguna de las dos.");
        if (dto.ProximaAccionFecha is { } prox && prox < DateOnly.FromDateTime(DateTime.Today))
            throw new ArgumentException("La fecha de la próxima acción no puede ser pasada.");

        var ahora = DateTime.Now;
        var fecha = dto.Fecha ?? ahora;
        if (fecha > ahora.AddMinutes(5))
            throw new ArgumentException("La fecha de la actividad no puede ser futura.");

        // Un cliente desactivado ya no recibe actividades nuevas (su historial sí se conserva)
        if (!await db.Clientes.AnyAsync(c => c.Id == dto.ClienteId && c.Activo))
            throw new ArgumentException("El cliente no existe o está desactivado.");

        if (dto.CotizacionId is { } cotId)
        {
            var duenio = await db.Cotizacions
                .Where(c => c.Id == cotId)
                .Select(c => (int?)c.ClienteId)
                .FirstOrDefaultAsync();
            if (duenio is null)
                throw new ArgumentException("La cotización no existe.");
            if (duenio != dto.ClienteId)
                throw new ArgumentException("La cotización no pertenece a ese cliente.");
        }

        var a = new Actividad
        {
            ClienteId = dto.ClienteId,
            CotizacionId = dto.CotizacionId,
            Tipo = tipo,
            Fecha = fecha,
            Nota = nota,
            ProximaAccionFecha = dto.ProximaAccionFecha,
            ProximaAccion = accion,
            Completada = false
        };

        db.Actividades.Add(a);
        await db.SaveChangesAsync();
        return ADto(a);
    }

    // Marca como hecho el seguimiento. false = no existe la actividad. Completar dos veces no da error.
    public async Task<bool> CompletarAsync(int id)
    {
        var a = await db.Actividades.FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return false;

        if (a.ProximaAccionFecha is null)
            throw new ArgumentException("Esta actividad no tiene un seguimiento pendiente.");

        a.Completada = true;
        await db.SaveChangesAsync();
        return true;
    }

    // Dapper + vista: seguimientos con fecha hasta dentro de "dias" días (0 = hoy y atrasados)
    public async Task<List<SeguimientoPendienteDto>> ListarPendientesAsync(int dias, int? clienteId)
    {
        if (dias < 0 || dias > 365)
            throw new ArgumentException("Los días deben estar entre 0 y 365.");

        using var cn = factory.Create();
        var filas = await cn.QueryAsync<SeguimientoPendienteDto>(
            """
            SELECT Id, ClienteId, Cliente, Empresa, Telefono, LinkWhatsApp, CotizacionId, CotizacionCodigo,
                   Tipo, Nota, ProximaAccion, ProximaAccionFecha, DiasRestantes
            FROM dbo.vw_SeguimientosPendientes
            WHERE DiasRestantes <= @Dias
              AND (@ClienteId IS NULL OR ClienteId = @ClienteId)
            ORDER BY ProximaAccionFecha, Id
            """,
            new { Dias = dias, ClienteId = clienteId });
        return filas.ToList();
    }

    // Dapper + vista: línea de tiempo del cliente, lo más reciente primero. null = el cliente no existe
    public async Task<List<HistorialItemDto>?> HistorialAsync(int clienteId, int limite)
    {
        if (limite < 1 || limite > 1000)
            throw new ArgumentException("El límite debe estar entre 1 y 1000.");

        // Se incluyen clientes desactivados: desactivar no borra su historia
        if (!await db.Clientes.AnyAsync(c => c.Id == clienteId))
            return null;

        using var cn = factory.Create();
        var filas = await cn.QueryAsync<HistorialItemDto>(
            """
            SELECT TOP (@Limite) Fecha, Categoria, Evento, Titulo, Detalle, Monto, ReferenciaId
            FROM dbo.vw_HistorialCliente
            WHERE ClienteId = @ClienteId
            ORDER BY Fecha DESC, ReferenciaId DESC
            """,
            new { ClienteId = clienteId, Limite = limite });
        return filas.ToList();
    }
}
