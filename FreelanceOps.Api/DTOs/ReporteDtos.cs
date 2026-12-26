namespace FreelanceOps.Api.DTOs;

// Los nombres y tipos coinciden con las columnas de cada vista
public record IngresoMensualDto(
    int Anio,
    int Mes,
    int CantidadPagos,
    decimal Total);

public record VentaPorServicioDto(
    string Servicio,
    int VecesVendido,
    decimal MontoVendido);

// TasaPct = aceptadas / (aceptadas + rechazadas + vencidas); es null mientras no haya ninguna resuelta
public record TasaConversionDto(
    int Anio,
    int Mes,
    int Enviadas,
    int Aceptadas,
    int Rechazadas,
    int Vencidas,
    int Abiertas,
    decimal? TasaPct);