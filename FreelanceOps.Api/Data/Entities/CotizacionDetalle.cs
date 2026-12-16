using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class CotizacionDetalle
{
    public int Id { get; set; }

    public int CotizacionId { get; set; }

    public int? ServicioId { get; set; }

    public string Descripcion { get; set; } = null!;

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }

    public decimal? Subtotal { get; set; }

    public virtual Cotizacion Cotizacion { get; set; } = null!;

    public virtual Servicio? Servicio { get; set; }
}
