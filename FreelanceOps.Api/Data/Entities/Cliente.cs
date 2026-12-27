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

    // NUEVO, CONTACTADO, INTERESADO, CLIENTE o DESCARTADO
    public string Etapa { get; set; } = "CLIENTE";

    public int? ServicioInteresId { get; set; }

    public decimal? PresupuestoEstimado { get; set; }

    public string? MotivoDescarte { get; set; }

    public DateTime? FechaConversion { get; set; }

    public virtual ICollection<Cotizacion> Cotizacions { get; set; } = new List<Cotizacion>();

    public virtual ICollection<Proyecto> Proyectos { get; set; } = new List<Proyecto>();
}
