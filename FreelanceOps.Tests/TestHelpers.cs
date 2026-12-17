using FreelanceOps.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FreelanceOps.Tests;

public static class TestHelpers
{
    // Cada test recibe su propia base en memoria (nombre único) para que no se contaminen
    public static FreelanceOpsContext CrearContexto()
    {
        var options = new DbContextOptionsBuilder<FreelanceOpsContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FreelanceOpsContext(options);
    }

    // La fábrica solo guarda el connection string; no abre conexión hasta llamar a Create()
    public static DbConnectionFactory CrearFactory()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:FreelanceOps"] = "Server=no-se-usa;Database=x;"
            })
            .Build();
        return new DbConnectionFactory(config);
    }
}