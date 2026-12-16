using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Mantenimiento
{
    public int Id { get; set; }

    public int ProyectoId { get; set; }

    public DateOnly FechaInicio { get; set; }

    public DateOnly FechaFinGratis { get; set; }

    public decimal? CuotaMensual { get; set; }

    public bool Activo { get; set; }

    public virtual Proyecto Proyecto { get; set; } = null!;
}
