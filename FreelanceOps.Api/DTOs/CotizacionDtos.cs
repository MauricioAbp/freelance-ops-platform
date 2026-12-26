using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record CotizacionItemDto(
    int? ServicioId,
    [MaxLength(300)] string? Descripcion,
    [Range(1, 100)] int Cantidad,
    [Range(0, 1_000_000)] decimal? PrecioUnitario);

public record CotizacionCrearDto(
    [Required] int ClienteId,
    [Range(0, 1_000_000)] decimal Descuento,
    [MaxLength(1000)] string? Observaciones,
    [Required, MinLength(1)] List<CotizacionItemDto> Items);

public record AceptarCotizacionDto(
    [Required, MaxLength(150)] string NombreProyecto,
    DateTime? FechaEntregaEstimada);

// La fecha de validez es opcional: si se indica, reemplaza a la de la cotización al enviarla
// SeguimientoDias (1 a 60): si se indica, se programa un recordatorio de seguimiento para ese día
public record EnviarCotizacionDto(DateTime? FechaValidez, [Range(1, 60)] int? SeguimientoDias = null);

public record EnviarCotizacionResultadoDto(DateTime FechaEnvio, DateTime FechaValidez);

// Motivos válidos (los valida sp_RechazarCotizacion): PRECIO, COMPETENCIA, SIN_PRESUPUESTO, SIN_RESPUESTA, OTRO
public record RechazarCotizacionDto(
    [Required, MaxLength(20)] string Motivo,
    [MaxLength(300)] string? Nota);

public class CotizacionResumenDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string? Empresa { get; set; }
    public DateTime Fecha { get; set; }
    public DateTime FechaValidez { get; set; }
    public string Estado { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal Total { get; set; }
    public DateTime? FechaEnvio { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    public string? MotivoRechazo { get; set; }
}