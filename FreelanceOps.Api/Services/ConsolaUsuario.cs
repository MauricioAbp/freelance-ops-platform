using System.Text;

namespace FreelanceOps.Api.Services;

// dotnet run --project FreelanceOps.Api -- crear-usuario <nombre>
public static class ConsolaUsuario
{
    public static async Task EjecutarAsync(AuthService auth, string nombre)
    {
        var password = Leer("Contraseña (mínimo 10 caracteres): ");
        if (password != Leer("Repite la contraseña: "))
        {
            Console.WriteLine("Las contraseñas no coinciden.");
            Environment.ExitCode = 1;
            return;
        }

        try
        {
            var nuevo = await auth.GuardarUsuarioAsync(nombre, password);
            Console.WriteLine(nuevo ? "Usuario creado." : "Contraseña actualizada.");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine(ex.Message);
            Environment.ExitCode = 1;
        }
    }

    private static string Leer(string etiqueta)
    {
        Console.Write(etiqueta);

        // Algunas terminales (mintty) no permiten ocultar lo escrito
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? "";

        var texto = new StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter) break;
            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (texto.Length > 0) texto.Length--;
            }
            else if (!char.IsControl(tecla.KeyChar)) texto.Append(tecla.KeyChar);
        }
        Console.WriteLine();
        return texto.ToString();
    }
}
