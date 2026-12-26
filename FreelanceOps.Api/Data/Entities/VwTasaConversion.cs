using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class VwTasaConversion
{
    public int? Anio { get; set; }

    public int? Mes { get; set; }

    public int? Enviadas { get; set; }

    public int? Aceptadas { get; set; }

    public int? Rechazadas { get; set; }

    public int? Vencidas { get; set; }

    public int? Abiertas { get; set; }

    public decimal? TasaPct { get; set; }
}
