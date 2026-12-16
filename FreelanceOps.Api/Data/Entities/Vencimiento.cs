using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Vencimiento
{
    public int Id { get; set; }

    public int ProyectoId { get; set; }

    public string Tipo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public DateOnly FechaVencimiento { get; set; }

    public decimal? Monto { get; set; }

    public bool PagaCliente { get; set; }

    public bool Renovado { get; set; }

    public virtual Proyecto Proyecto { get; set; } = null!;
}
