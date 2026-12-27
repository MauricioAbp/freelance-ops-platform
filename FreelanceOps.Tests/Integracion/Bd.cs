using System.Data;
using System.Text.RegularExpressions;
using Dapper;
using Microsoft.Data.SqlClient;

namespace FreelanceOps.Tests.Integracion;

// Recrea FreelanceOps_Test una sola vez por ejecución de tests
public class BaseDatosFixture
{
    public BaseDatosFixture()
    {
        var script = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "freelance_ops.sql"));

        // El script crea y usa "FreelanceOps": se redirige a la base de pruebas
        var patron = @"\b(CREATE DATABASE|USE)\s+FreelanceOps\b";
        if (Regex.Matches(script, patron).Count != 2)
            throw new InvalidOperationException("No se encontró CREATE DATABASE / USE en el script.");
        script = Regex.Replace(script, patron, $"$1 {Bd.NombreBase}");

        using var cn = new SqlConnection(Bd.CsMaster);
        cn.Open();
        cn.Execute(
            $"IF DB_ID('{Bd.NombreBase}') IS NOT NULL BEGIN " +
            $"ALTER DATABASE [{Bd.NombreBase}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
            $"DROP DATABASE [{Bd.NombreBase}]; END", commandTimeout: 120);

        // "GO" no es T-SQL: lo entiende SSMS, no SqlClient. Se ejecuta lote por lote.
        foreach (var lote in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(lote))
                cn.Execute(lote, commandTimeout: 120);
    }
}

[CollectionDefinition("BD")]
public class BdCollection : ICollectionFixture<BaseDatosFixture> { }

public static class Bd
{
    public const string NombreBase = "FreelanceOps_Test";

    private static readonly string Servidor =
        Environment.GetEnvironmentVariable("FREELANCEOPS_TEST_SERVER") ?? @"localhost\SQLEXPRESS";

    public static string CsMaster =>
        $"Server={Servidor};Database=master;Trusted_Connection=True;TrustServerCertificate=True;";

    public static string Cs =>
        $"Server={Servidor};Database={NombreBase};Trusted_Connection=True;TrustServerCertificate=True;";

    public static SqlConnection Conectar() => new(Cs);

    public static async Task<T> EscalarAsync<T>(string sql, object? param = null)
    {
        using var cn = Conectar();
        return await cn.ExecuteScalarAsync<T>(sql, param) ?? throw new InvalidOperationException("Sin resultado.");
    }

    // Cada test crea sus propios datos, así no dependen entre sí
    public static async Task<int> NuevoClienteAsync()
    {
        using var cn = Conectar();
        return await cn.ExecuteScalarAsync<int>(
            // Con un trigger en la tabla no se puede usar OUTPUT sin INTO
            "INSERT dbo.Cliente (Nombre) VALUES (@n); SELECT CAST(SCOPE_IDENTITY() AS INT);",
            new { n = "Cliente " + Guid.NewGuid().ToString("N")[..8] });
    }

    // precios: un detalle por cada precio. Array vacío = cotización sin ítems
    public static async Task<int> NuevaCotizacionAsync(
        string estado = "ENVIADA", decimal descuento = 0,
        decimal[]? precios = null, DateTime? validaHasta = null)
    {
        precios ??= [650m, 100m];
        var clienteId = await NuevoClienteAsync();

        using var cn = Conectar();
        var id = await cn.ExecuteScalarAsync<int>(
            """
            INSERT dbo.Cotizacion (ClienteId, Estado, Descuento, FechaValidez)
            OUTPUT inserted.Id
            VALUES (@clienteId, @estado, @descuento, @valida)
            """,
            new { clienteId, estado, descuento, valida = (validaHasta ?? DateTime.Today.AddDays(15)).Date });

        foreach (var precio in precios)
            await cn.ExecuteAsync(
                "INSERT dbo.CotizacionDetalle (CotizacionId, Descripcion, PrecioUnitario) VALUES (@id, N'Ítem', @precio)",
                new { id, precio });

        return id;
    }

    public static async Task<int> AceptarCotizacionAsync(int cotizacionId)
    {
        using var cn = Conectar();
        var p = new DynamicParameters();
        p.Add("@CotizacionId", cotizacionId);
        p.Add("@NombreProyecto", "Proyecto test");
        p.Add("@ProyectoId", dbType: DbType.Int32, direction: ParameterDirection.Output);
        await cn.ExecuteAsync("dbo.sp_AceptarCotizacion", p, commandType: CommandType.StoredProcedure);
        return p.Get<int>("@ProyectoId");
    }

    public static async Task<dynamic> EnviarCotizacionAsync(
        int cotizacionId, DateTime? fechaValidez = null, int? seguimientoDias = null)
    {
        using var cn = Conectar();
        var p = new DynamicParameters();
        p.Add("@CotizacionId", cotizacionId);
        p.Add("@FechaValidez", fechaValidez?.Date, DbType.Date);
        p.Add("@SeguimientoDias", seguimientoDias, DbType.Int32);
        return await cn.QuerySingleAsync("dbo.sp_EnviarCotizacion", p, commandType: CommandType.StoredProcedure);
    }

    public static async Task RechazarCotizacionAsync(int cotizacionId, string? motivo = "PRECIO", string? nota = null)
    {
        using var cn = Conectar();
        var p = new DynamicParameters();
        p.Add("@CotizacionId", cotizacionId);
        p.Add("@Motivo", motivo, DbType.AnsiString, size: 20);
        p.Add("@Nota", nota, DbType.String, size: 300);
        await cn.ExecuteAsync("dbo.sp_RechazarCotizacion", p, commandType: CommandType.StoredProcedure);
    }

    public static async Task<int> MarcarVencidasAsync()
    {
        using var cn = Conectar();
        return await cn.ExecuteScalarAsync<int>("dbo.sp_MarcarCotizacionesVencidas", commandType: CommandType.StoredProcedure);
    }

    public static Task<int> ClienteDeAsync(int cotizacionId) =>
        EscalarAsync<int>("SELECT ClienteId FROM dbo.Cotizacion WHERE Id = @cotizacionId", new { cotizacionId });

    // Inserta directo (sin pasar por el servicio) para poder probar los CHECK de la tabla
    public static async Task<int> NuevaActividadAsync(
        int clienteId, string tipo = "NOTA", string nota = "Nota de prueba", DateTime? fecha = null,
        DateTime? proximaFecha = null, string? proximaAccion = null, int? cotizacionId = null, bool completada = false)
    {
        using var cn = Conectar();
        return await cn.ExecuteScalarAsync<int>(
            """
            INSERT dbo.Actividad (ClienteId, CotizacionId, Tipo, Fecha, Nota, ProximaAccionFecha, ProximaAccion, Completada)
            OUTPUT inserted.Id
            VALUES (@clienteId, @cotizacionId, @tipo, @fecha, @nota, @proximaFecha, @proximaAccion, @completada)
            """,
            new { clienteId, cotizacionId, tipo, fecha = fecha ?? DateTime.Now, nota, proximaFecha = proximaFecha?.Date, proximaAccion, completada });
    }

    public static async Task<int> NuevoProyectoAsync(decimal monto)
    {
        var cotizacionId = await NuevaCotizacionAsync(precios: [monto]);
        return await AceptarCotizacionAsync(cotizacionId);
    }

    public static async Task<dynamic> RegistrarPagoAsync(
        int proyectoId, decimal monto, string metodo = "YAPE", string concepto = "PARCIAL")
    {
        using var cn = Conectar();
        var p = new DynamicParameters();
        p.Add("@ProyectoId", proyectoId);
        p.Add("@Monto", monto, DbType.Decimal);
        p.Add("@Metodo", metodo);
        p.Add("@Concepto", concepto);
        return await cn.QuerySingleAsync("dbo.sp_RegistrarPago", p, commandType: CommandType.StoredProcedure);
    }

    // Devuelve la SqlException si la acción falla, o null si funcionó
    public static async Task<SqlException?> CapturarAsync(Func<Task> accion)
    {
        try { await accion(); return null; }
        catch (SqlException ex) { return ex; }
    }
}