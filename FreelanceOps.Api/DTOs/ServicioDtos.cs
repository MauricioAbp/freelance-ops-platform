using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record ServicioDto(int Id, string Nombre, string? Descripcion, string Tipo, decimal PrecioBase, bool Activo);

public record ServicioGuardarDto(
    [Required, MaxLength(100)] string Nombre,
    [MaxLength(300)] string? Descripcion,
    [Required, RegularExpression("^(SERVICIO|EXTRA)$")] string Tipo,
    [Range(0, 1_000_000)] decimal PrecioBase);
