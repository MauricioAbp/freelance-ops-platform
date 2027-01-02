using FreelanceOps.Api.Data;
using FreelanceOps.Api.DTOs;
using FreelanceOps.Api.Services;
using Microsoft.Extensions.Configuration;

namespace FreelanceOps.Tests;

public class AuthServiceTests
{
    private const string Clave = "una-clave-de-prueba";

    private static (AuthService svc, FreelanceOpsContext db) Crear()
    {
        var db = TestHelpers.CrearContexto();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "clave-solo-para-pruebas-de-32-caracteres-o-mas"
            })
            .Build();
        return (new AuthService(db, config), db);
    }

    [Fact]
    public async Task Login_Correcto_DevuelveToken()
    {
        var (svc, db) = Crear();
        await svc.GuardarUsuarioAsync("Mauricio", Clave);

        var r = await svc.LoginAsync(new LoginDto(" MAURICIO ", Clave));

        Assert.NotNull(r);
        Assert.Equal("mauricio", r!.Usuario);
        Assert.Equal(3, r.Token.Split('.').Length);
        Assert.NotEqual(Clave, db.Usuarios.Single().PasswordHash);
    }

    [Fact]
    public async Task Login_DatosIncorrectos_DevuelveNull()
    {
        var (svc, _) = Crear();
        await svc.GuardarUsuarioAsync("mauricio", Clave);

        Assert.Null(await svc.LoginAsync(new LoginDto("mauricio", "otra-contraseña")));
        Assert.Null(await svc.LoginAsync(new LoginDto("nadie", Clave)));
    }

    [Fact]
    public async Task Guardar_UsuarioExistente_CambiaLaContrasena()
    {
        var (svc, db) = Crear();
        Assert.True(await svc.GuardarUsuarioAsync("mauricio", Clave));

        Assert.False(await svc.GuardarUsuarioAsync("mauricio", "contraseña-nueva"));

        Assert.Single(db.Usuarios);
        Assert.Null(await svc.LoginAsync(new LoginDto("mauricio", Clave)));
        Assert.NotNull(await svc.LoginAsync(new LoginDto("mauricio", "contraseña-nueva")));
    }

    [Fact]
    public async Task Guardar_ContrasenaCorta_Lanza()
    {
        var (svc, db) = Crear();

        await Assert.ThrowsAsync<ArgumentException>(() => svc.GuardarUsuarioAsync("mauricio", "corta"));
        Assert.Empty(db.Usuarios);
    }
}
