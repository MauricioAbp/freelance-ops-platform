using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record ProspectoDto(
    int Id, string Nombre, string? Empresa, string? Telefono, string? Email, string? Rubro,
    string? Origen, string? Notas, string Etapa, int? ServicioInteresId,
    decimal? PresupuestoEstimado, string? MotivoDescarte, DateTime FechaRegistro);

public record ProspectoGuardarDto(
    [Required, MaxLength(120)] string Nombre,
    [MaxLength(150)] string? Empresa,
    [RegularExpression(@"^9\d{8}$", ErrorMessage = "Celular de 9 dígitos que empiece con 9")] string? Telefono,
    [EmailAddress, MaxLength(120)] string? Email,
    [MaxLength(80)] string? Rubro,
    [RegularExpression("^(REFERIDO|FLYER|REDES|PORTAFOLIO|OTRO)$")] string? Origen,
    [MaxLength(500)] string? Notas,
    int? ServicioInteresId,
    [Range(0, 1_000_000)] decimal? PresupuestoEstimado);

public record CambiarEtapaDto(
    [Required, RegularExpression("^(NUEVO|CONTACTADO|INTERESADO)$",
        ErrorMessage = "Etapa inválida. Para convertir o descartar usa sus endpoints.")] string Etapa);

public record DescartarProspectoDto([Required, MaxLength(300)] string Motivo);
