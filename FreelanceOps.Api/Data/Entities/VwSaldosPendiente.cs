using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class VwSaldosPendiente
{
    public int ProyectoId { get; set; }

    public string Proyecto { get; set; } = null!;

    public string Cliente { get; set; } = null!;

    public string? Telefono { get; set; }

    public string? LinkWhatsApp { get; set; }

    public string Estado { get; set; } = null!;

    public decimal MontoTotal { get; set; }

    public decimal Pagado { get; set; }

    public decimal? Saldo { get; set; }
}
