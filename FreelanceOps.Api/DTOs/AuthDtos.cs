using System.ComponentModel.DataAnnotations;

namespace FreelanceOps.Api.DTOs;

public record LoginDto(
    [Required, MaxLength(50)] string Usuario,
    [Required, MaxLength(200)] string Password);

// Expira está en UTC
public record LoginResultadoDto(string Token, DateTime Expira, string Usuario);
