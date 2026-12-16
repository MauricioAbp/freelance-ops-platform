using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Proyecto
{
    public int Id { get; set; }

    public int CotizacionId { get; set; }

    public int ClienteId { get; set; }

    public string Nombre { get; set; } = null!;

    public decimal MontoTotal { get; set; }

    public string Estado { get; set; } = null!;

    public DateOnly FechaInicio { get; set; }

    public DateOnly? FechaEntregaEstimada { get; set; }

    public DateOnly? FechaEntrega { get; set; }

    public string? UrlProduccion { get; set; }

    public string? Notas { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual Cotizacion Cotizacion { get; set; } = null!;

    public virtual Mantenimiento? Mantenimiento { get; set; }

    public virtual ICollection<Pago> Pagos { get; set; } = new List<Pago>();

    public virtual ICollection<Vencimiento> Vencimientos { get; set; } = new List<Vencimiento>();
}
