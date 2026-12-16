using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record ClienteDto(int Id, string Nombre, string? Empresa, string? Telefono,
    string? Email, string? Rubro, string? Origen, string? Notas);

public record ClienteGuardarDto(
    [Required, MaxLength(120)] string Nombre,
    [MaxLength(150)] string? Empresa,
    [RegularExpression(@"^9\d{8}$", ErrorMessage = "Celular de 9 dígitos que empiece con 9")] string? Telefono,
    [EmailAddress] string? Email,
    [MaxLength(80)] string? Rubro,
    [RegularExpression("^(REFERIDO|FLYER|REDES|PORTAFOLIO|OTRO)$")] string? Origen,
    [MaxLength(500)] string? Notas);