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
}