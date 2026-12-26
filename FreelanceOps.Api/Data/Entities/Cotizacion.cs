using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Cotizacion
{
    public int Id { get; set; }

    public string? Codigo { get; set; }

    public int ClienteId { get; set; }

    public DateOnly Fecha { get; set; }

    public DateOnly FechaValidez { get; set; }

    public string Estado { get; set; } = null!;

    public decimal Descuento { get; set; }

    public string? Observaciones { get; set; }

    public DateTime? FechaRespuesta { get; set; }

    public DateTime? FechaEnvio { get; set; }

    public string? MotivoRechazo { get; set; }

    public string? NotaRespuesta { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual ICollection<CotizacionDetalle> CotizacionDetalles { get; set; } = new List<CotizacionDetalle>();

    public virtual Proyecto? Proyecto { get; set; }
}
