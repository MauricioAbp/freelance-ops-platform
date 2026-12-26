using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record ActividadDto(
    int Id,
    int ClienteId,
    int? CotizacionId,
    string Tipo,
    DateTime Fecha,
    string Nota,
    DateOnly? ProximaAccionFecha,
    string? ProximaAccion,
    bool Completada);

// Tipos válidos (los valida ActividadService): LLAMADA, WHATSAPP, CORREO, REUNION, NOTA.
// ProximaAccionFecha y ProximaAccion van juntas o ninguna. Fecha es opcional: por defecto, ahora.
public record CrearActividadDto(
    [Range(1, int.MaxValue)] int ClienteId,
    int? CotizacionId,
    [Required] string Tipo,
    [Required, StringLength(500)] string Nota,
    DateTime? Fecha,
    DateOnly? ProximaAccionFecha,
    [StringLength(200)] string? ProximaAccion);

// Lo que sale de vw_SeguimientosPendientes. DiasRestantes: 0 = hoy, negativo = atrasado.
// (Dapper no mapea DateOnly por defecto, por eso la fecha es DateTime.)
public record SeguimientoPendienteDto(
    int Id,
    int ClienteId,
    string Cliente,
    string? Empresa,
    string? Telefono,
    string? LinkWhatsApp,
    int? CotizacionId,
    string? CotizacionCodigo,
    string Tipo,
    string Nota,
    string ProximaAccion,
    DateTime ProximaAccionFecha,
    int DiasRestantes);

// Una fila de vw_HistorialCliente. Categoria: ACTIVIDAD, COTIZACION, PROYECTO o PAGO
public record HistorialItemDto(
    DateTime Fecha,
    string Categoria,
    string Evento,
    string Titulo,
    string? Detalle,
    decimal? Monto,
    int ReferenciaId);
