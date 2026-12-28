using Npgsql;
using Microsoft.EntityFrameworkCore;
using OpenPOS.Server.Data;

namespace OpenPOS.Server.Configuration;

public sealed class ServerSetupWizard
{
    private readonly ServerConfigurationStore _store;

    public ServerSetupWizard(ServerConfigurationStore store) => _store = store;

    public async Task<ServerConfiguration> RunAsync(CancellationToken cancellationToken = default)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new InvalidOperationException(
                "OpenPOS Server needs an interactive terminal for first-run setup. Run it from a terminal, or provide OPENPOS_DATABASE.");

        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  ____                  ____   ____  _____");
        Console.WriteLine(" / __ \\                |  _ \\ / __ \\/ ____|");
        Console.WriteLine("| |  | |_ __   ___ _ __ | |_) | |  | | (___");
        Console.WriteLine("| |  | | '_ \\ / _ \\ '_ \\|  _ <| |  | |\\___ \\");
        Console.WriteLine("| |__| | |_) |  __/ | | | |_) | |__| |____) |");
        Console.WriteLine(" \\____/| .__/ \\___|_| |_|____/ \\____/|_____/");
        Console.WriteLine("        |_|");
        Console.ResetColor();
        Console.WriteLine();
        Console.WriteLine("OPENPOS SERVER — FIRST-RUN CONFIGURATION");
        Console.WriteLine("Connect to an existing PostgreSQL database.");
        Console.WriteLine("PostgreSQL must already be installed and the database/role created.");
        Console.WriteLine();

        var host = Prompt("PostgreSQL host", "localhost");
        var port = PromptInt("PostgreSQL port", 5432, 1, 65535);
        var database = Prompt("Database name", "openpos");
        var username = Prompt("Database username", "openpos");
        var password = PromptSecret("Database password");

        var connectionBuilder = new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = database,
            Username = username,
            Password = password,
            Timeout = 8,
            CommandTimeout = 30,
            Pooling = true,
            ApplicationName = "OpenPOS.Server"
        };

        Console.WriteLine();
        Console.Write("Testing PostgreSQL connection... ");
        await using (var connection = new NpgsqlConnection(connectionBuilder.ConnectionString))
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT version()", connection);
            var version = (string?)await command.ExecuteScalarAsync(cancellationToken);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("CONNECTED");
            Console.ResetColor();
            if (!string.IsNullOrWhiteSpace(version))
                Console.WriteLine($"  {version.Split('\n')[0]}");
        }

        Console.WriteLine();
        Console.WriteLine("Applying OpenPOS database migrations...");
        var options = new DbContextOptionsBuilder<OpenPosDbContext>()
            .UseNpgsql(connectionBuilder.ConnectionString)
            .Options;
        await using (var db = new OpenPosDbContext(options))
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Database schema is up to date.");
        Console.ResetColor();

        Console.WriteLine();
        Console.WriteLine("NETWORK");
        Console.WriteLine("The server will initially listen on this PC only.");
        Console.WriteLine("LAN access will be enabled after server authentication is implemented.");
        var portNumber = PromptInt("OpenPOS web port", 8765, 1, 65535);
        var listenUrl = $"http://127.0.0.1:{portNumber}";

        var configuration = new ServerConfiguration
        {
            DatabaseConnectionString = connectionBuilder.ConnectionString,
            ListenUrl = listenUrl
        };

        _store.Save(configuration);
        password = string.Empty;

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("SETUP COMPLETE");
        Console.ResetColor();
        Console.WriteLine("Configuration saved using the operating system's protection facilities.");
        Console.WriteLine($"Web console: {listenUrl}");
        Console.WriteLine("Starting OpenPOS Server...");
        return configuration;
    }

    private static string Prompt(string label, string defaultValue)
    {
        Console.Write($"{label} [{defaultValue}]: ");
        var value = Console.ReadLine();
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value.Trim();
    }

    private static int PromptInt(string label, int defaultValue, int minimum, int maximum)
    {
        while (true)
        {
            var value = Prompt(label, defaultValue.ToString());
            if (int.TryParse(value, out var parsed) && parsed >= minimum && parsed <= maximum)
                return parsed;
            Console.WriteLine($"Enter a number between {minimum} and {maximum}.");
        }
    }

    private static string PromptSecret(string label)
    {
        Console.Write($"{label}: ");
        var value = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                break;
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (value.Length > 0)
                    value.Length--;
                continue;
            }
            if (!char.IsControl(key.KeyChar))
                value.Append(key.KeyChar);
        }
        return value.ToString();
    }
}
