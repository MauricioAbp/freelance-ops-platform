namespace FreelanceOps.Api.DTOs;

public record ServicioDto(int Id, string Nombre, string? Descripcion, string Tipo, decimal PrecioBase);