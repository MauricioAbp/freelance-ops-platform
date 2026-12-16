namespace FreelanceOps.Api.DTOs;

public record CotizacionPdfDto(
    int Id,
    string Codigo,
    string ClienteNombre,
    string? ClienteEmpresa,
    string? ClienteEmail,
    string? ClienteTelefono,
    DateOnly Fecha,
    DateOnly FechaValidez,
    string Estado,
    string? Observaciones,
    decimal Descuento,
    IReadOnlyList<CotizacionPdfItemDto> Items);

public record CotizacionPdfItemDto(
    string Descripcion,
    int Cantidad,
    decimal PrecioUnitario);
