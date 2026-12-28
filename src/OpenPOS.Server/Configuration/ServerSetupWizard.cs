using Npgsql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OpenPOS.Server.Data;

namespace OpenPOS.Server.Configuration;

public sealed class ServerSetupWizard
{
    private readonly ServerConfigurationStore _store;
    public ServerSetupWizard(ServerConfigurationStore store) => _store = store;

    public async Task<ServerConfiguration> RunAsync(CancellationToken cancellationToken = default)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new InvalidOperationException("OpenPOS Server needs an interactive terminal for first-run setup.");

        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("OPENPOS SERVER — FIRST-RUN CONFIGURATION");
        Console.ResetColor();
        Console.WriteLine("Connect to an existing PostgreSQL server. PostgreSQL must already be installed.");
        Console.WriteLine();

        var host = Prompt("PostgreSQL host", "localhost");
        var port = PromptInt("PostgreSQL port", 5432, 1, 65535);
        var database = Prompt("Database name", "openpos");
        var username = Prompt("Database username", "openpos");
        var password = PromptSecret("Database password");
        var connectionBuilder = new NpgsqlConnectionStringBuilder
        {
            Host = host, Port = port, Database = database, Username = username, Password = password,
            Timeout = 8, CommandTimeout = 30, Pooling = true, ApplicationName = "OpenPOS.Server"
        };

        Console.Write("Testing PostgreSQL connection... ");
        await using (var connection = new NpgsqlConnection(connectionBuilder.ConnectionString))
        {
            await connection.OpenAsync(cancellationToken);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("CONNECTED");
            Console.ResetColor();
        }

        Console.WriteLine("Applying database migrations...");
        var options = new DbContextOptionsBuilder<OpenPosDbContext>().UseNpgsql(connectionBuilder.ConnectionString).ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)).Options;
        await using (var db = new OpenPosDbContext(options)) await db.Database.MigrateAsync(cancellationToken);
        Console.WriteLine("Database schema is up to date.");

        Console.WriteLine();
        Console.WriteLine("NETWORK");
        Console.WriteLine("1. This PC only (recommended for initial testing).");
        Console.WriteLine("2. Trusted local network (self-checkout discovery).");
        Console.WriteLine("WARNING: LAN mode currently uses HTTP. Use only on a trusted isolated LAN; never expose it to the internet.");
        var mode = Prompt("Listener mode (1/2)", "1");
        var allowLan = mode == "2";
        var portNumber = PromptInt("OpenPOS TCP/HTTP port", 8765, 1, 65535);
        var listenUrl = allowLan ? $"http://0.0.0.0:{portNumber}" : $"http://127.0.0.1:{portNumber}";

        var configuration = new ServerConfiguration
        {
            DatabaseConnectionString = connectionBuilder.ConnectionString,
            ListenUrl = listenUrl,
            AllowInsecureLan = allowLan
        };
        _store.Save(configuration);
        password = string.Empty;
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("SETUP COMPLETE — STARTING OPENPOS SERVER");
        Console.ResetColor();
        Console.WriteLine($"Listener: {listenUrl}");
        if (allowLan) Console.WriteLine("LAN discovery enabled. Restrict access with your firewall to the store network.");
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
            if (int.TryParse(value, out var parsed) && parsed >= minimum && parsed <= maximum) return parsed;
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
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); break; }
            if (key.Key == ConsoleKey.Backspace) { if (value.Length > 0) value.Length--; continue; }
            if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
        }
        return value.ToString();
    }
}