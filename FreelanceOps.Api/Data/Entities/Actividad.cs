namespace FreelanceOps.Api.Data.Entities;

// Un contacto o nota con un cliente; opcionalmente deja una próxima acción con fecha
public partial class Actividad
{
    public int Id { get; set; }

    public int ClienteId { get; set; }

    public int? CotizacionId { get; set; }

    public string Tipo { get; set; } = null!;

    public DateTime Fecha { get; set; }

    public string Nota { get; set; } = null!;

    public DateOnly? ProximaAccionFecha { get; set; }

    public string? ProximaAccion { get; set; }

    public bool Completada { get; set; }
}
