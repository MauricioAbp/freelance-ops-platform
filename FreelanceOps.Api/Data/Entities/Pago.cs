using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Pago
{
    public int Id { get; set; }

    public int ProyectoId { get; set; }

    public DateOnly Fecha { get; set; }

    public decimal Monto { get; set; }

    public string Metodo { get; set; } = null!;

    public string Concepto { get; set; } = null!;

    public string? Nota { get; set; }

    public DateTime? FechaAnulacion { get; set; }

    public string? MotivoAnulacion { get; set; }

    public virtual Proyecto Proyecto { get; set; } = null!;
}
