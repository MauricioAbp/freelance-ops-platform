namespace FreelanceOps.Api.Data.Entities;

public class Usuario
{
    public int Id { get; set; }

    public string NombreUsuario { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }
}
