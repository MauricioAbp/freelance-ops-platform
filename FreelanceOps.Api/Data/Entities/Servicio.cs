using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Servicio
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public string Tipo { get; set; } = null!;

    public decimal PrecioBase { get; set; }

    public bool Activo { get; set; }

    public virtual ICollection<CotizacionDetalle> CotizacionDetalles { get; set; } = new List<CotizacionDetalle>();
}
