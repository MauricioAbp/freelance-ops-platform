using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class VwIngresosPorMe
{
    public int? Anio { get; set; }

    public int? Mes { get; set; }

    public int? CantidadPagos { get; set; }

    public decimal? Total { get; set; }
}
