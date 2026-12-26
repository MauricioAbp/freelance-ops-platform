using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record RegistrarPagoDto(
    [Range(0.01, 1_000_000)] decimal Monto,
    [Required, RegularExpression("^(YAPE|PLIN|TRANSFERENCIA|EFECTIVO|OTRO)$")] string Metodo,
    [Required, RegularExpression("^(ADELANTO|PARCIAL|FINAL)$")] string Concepto,
    DateTime? Fecha,
    [MaxLength(300)] string? Nota);

public record AnularPagoDto([Required, MaxLength(300)] string Motivo);

// Lo que devuelve sp_RegistrarPago
public class PagoResultadoDto
{
    public int PagoId { get; set; }
    public decimal MontoTotal { get; set; }
    public decimal Pagado { get; set; }
    public decimal Saldo { get; set; }
}

public class PagoDto
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public decimal Monto { get; set; }
    public string Metodo { get; set; } = "";
    public string Concepto { get; set; } = "";
    public string? Nota { get; set; }
    public DateTime? FechaAnulacion { get; set; }
    public string? MotivoAnulacion { get; set; }
}