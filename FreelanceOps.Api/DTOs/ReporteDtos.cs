namespace FreelanceOps.Api.DTOs;

// Los nombres y tipos coinciden con las columnas de cada vista
public record IngresoMensualDto(
    int Anio,
    int Mes,
    int CantidadPagos,
    decimal Total);

public record VentaPorServicioDto(
    string Servicio,
    int VecesVendido,
    decimal MontoVendido);

// TasaPct = aceptadas / (aceptadas + rechazadas + vencidas); es null mientras no haya ninguna resuelta
public record TasaConversionDto(
    int Anio,
    int Mes,
    int Enviadas,
    int Aceptadas,
    int Rechazadas,
    int Vencidas,
    int Abiertas,
    decimal? TasaPct);

// Los reportes siguientes salen de procedimientos almacenados
public class EmbudoEtapaDto
{
    public string Etapa { get; set; } = "";
    public int Actuales { get; set; }
    public int Alcanzaron { get; set; }
    public decimal? PctCohorte { get; set; }
    public decimal? DiasPromedio { get; set; }
}

public class OrigenDto
{
    public string Origen { get; set; } = "";
    public int Registrados { get; set; }
    public int Clientes { get; set; }
    public int Descartados { get; set; }
    public int Abiertos { get; set; }
    public decimal MontoAceptado { get; set; }
    public decimal Cobrado { get; set; }
    public int Puesto { get; set; }
}

public class MotivoPerdidaDto
{
    public string Motivo { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal Monto { get; set; }
    public decimal PctCantidad { get; set; }
}

public class TiempoDto
{
    public string Metrica { get; set; } = "";
    public int Casos { get; set; }
    public decimal? Promedio { get; set; }
    public int? Minimo { get; set; }
    public int? Maximo { get; set; }
}

public class ResumenPeriodoDto
{
    public decimal Cotizado { get; set; }
    public decimal Aceptado { get; set; }
    public decimal Cobrado { get; set; }
    public decimal PorCobrarHoy { get; set; }
    public int ProspectosNuevos { get; set; }
    public int Convertidos { get; set; }
}
