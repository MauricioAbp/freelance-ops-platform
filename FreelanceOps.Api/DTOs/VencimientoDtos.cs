using System.ComponentModel.DataAnnotations;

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

// Lo que devuelve la API al registrar, actualizar o consultar un vencimiento
public record VencimientoDto(
    int Id,
    int ProyectoId,
    string Tipo,
    string Descripcion,
    DateOnly FechaVencimiento,
    decimal? Monto,
    bool PagaCliente,
    bool Renovado);

public record CrearVencimientoDto(
    [Range(1, int.MaxValue)] int ProyectoId,
    [Required] string Tipo,
    [Required, StringLength(200)] string Descripcion,
    [Required] DateOnly? FechaVencimiento,
    [Range(0, 99999999.99)] decimal? Monto,
    bool PagaCliente = true);

// PUT reemplaza todos los campos editables; el proyecto no se cambia
public record ActualizarVencimientoDto(
    [Required] string Tipo,
    [Required, StringLength(200)] string Descripcion,
    [Required] DateOnly? FechaVencimiento,
    [Range(0, 99999999.99)] decimal? Monto,
    [Required] bool? PagaCliente,
    [Required] bool? Renovado);
