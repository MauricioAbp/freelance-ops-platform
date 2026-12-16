using System;
using System.Collections.Generic;

namespace FreelanceOps.Api.Data.Entities;

public partial class Cliente
{
    public int Id { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Empresa { get; set; }

    public string? Telefono { get; set; }

    public string? Email { get; set; }

    public string? Rubro { get; set; }

    public string? Origen { get; set; }

    public string? Notas { get; set; }

    public DateTime FechaRegistro { get; set; }

    public bool Activo { get; set; }

    public virtual ICollection<Cotizacion> Cotizacions { get; set; } = new List<Cotizacion>();

    public virtual ICollection<Proyecto> Proyectos { get; set; } = new List<Proyecto>();
}
