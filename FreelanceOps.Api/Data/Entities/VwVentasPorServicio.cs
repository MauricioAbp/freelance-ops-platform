using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class VwVentasPorServicio
{
    public string Servicio { get; set; } = null!;

    public int? VecesVendido { get; set; }

    public decimal? MontoVendido { get; set; }
}
