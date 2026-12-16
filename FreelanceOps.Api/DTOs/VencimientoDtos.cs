namespace FreelanceOps.Api.DTOs;

public record VencimientoProximoDto(
    string Tipo,
    string Cliente,
    string? Telefono,
    string Proyecto,
    string Descripcion,
    DateTime Fecha,
    int DiasRestantes,
    decimal? Monto);
