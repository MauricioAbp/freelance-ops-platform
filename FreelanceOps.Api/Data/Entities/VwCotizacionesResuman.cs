using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class VwCotizacionesResuman
{
    public int Id { get; set; }

    public string? Codigo { get; set; }

    public string Cliente { get; set; } = null!;

    public string? Empresa { get; set; }

    public DateOnly Fecha { get; set; }

    public DateOnly FechaValidez { get; set; }

    public string Estado { get; set; } = null!;

    public decimal Subtotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal? Total { get; set; }

    public DateTime? FechaEnvio { get; set; }

    public DateTime? FechaRespuesta { get; set; }

    public string? MotivoRechazo { get; set; }
}
