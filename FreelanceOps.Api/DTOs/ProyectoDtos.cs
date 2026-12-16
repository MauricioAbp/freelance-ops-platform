using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public class ProyectoResumenDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string Estado { get; set; } = "";
    public decimal MontoTotal { get; set; }
    public decimal Pagado { get; set; }
    public decimal Saldo { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaEntregaEstimada { get; set; }
    public DateTime? FechaEntrega { get; set; }
    public string? UrlProduccion { get; set; }
}

public class SaldoPendienteDto
{
    public int ProyectoId { get; set; }
    public string Proyecto { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string? Telefono { get; set; }
    public string? LinkWhatsApp { get; set; }
    public string Estado { get; set; } = "";
    public decimal MontoTotal { get; set; }
    public decimal Pagado { get; set; }
    public decimal Saldo { get; set; }
}

public record CambiarEstadoDto(
    [Required, RegularExpression("^(ESPERANDO_CONTENIDO|EN_DESARROLLO|EN_REVISION|CANCELADO)$",
        ErrorMessage = "Estado inválido. Para entregar usa el endpoint /entregar.")] string Estado);

public record EntregarProyectoDto(
    [MaxLength(250)] string? UrlProduccion,
    DateTime? FechaEntrega,
    [Range(0, 60)] int MesesGratis = 6,
    [Range(0, 1_000_000)] decimal? CuotaMensual = null);