using Microsoft.EntityFrameworkCore;
using OpenPOS.Server.Configuration;
using OpenPOS.Server.Data;
using OpenPOS.Server.Endpoints;

var configurationStore = new ServerConfigurationStore();
ServerConfiguration serverConfiguration;

if (configurationStore.Exists)
{
    serverConfiguration = configurationStore.Load();
}
else if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENPOS_DATABASE")))
{
    var environmentUrl = Environment.GetEnvironmentVariable("OPENPOS_URL") ?? "http://127.0.0.1:8765";
    if (!Uri.TryCreate(environmentUrl, UriKind.Absolute, out var environmentUri) ||
        environmentUri.Scheme != Uri.UriSchemeHttp ||
        !Uri.IsLoopback(environmentUri))
    {
        throw new InvalidOperationException(
            "OPENPOS_URL must be a loopback HTTP URL until authentication and HTTPS are implemented.");
    }

    var environmentConnection = Environment.GetEnvironmentVariable("OPENPOS_DATABASE")!;
    var setupOptions = new DbContextOptionsBuilder<OpenPosDbContext>()
        .UseNpgsql(environmentConnection)
        .Options;
    await using (var setupDb = new OpenPosDbContext(setupOptions))
    {
        await setupDb.Database.MigrateAsync();
    }

    serverConfiguration = new ServerConfiguration
    {
        DatabaseConnectionString = environmentConnection,
        ListenUrl = environmentUrl
    };
    configurationStore.Save(serverConfiguration);
}
else
{
    serverConfiguration = await new ServerSetupWizard(configurationStore).RunAsync();
}

if (string.IsNullOrWhiteSpace(serverConfiguration.DatabaseConnectionString))
    throw new InvalidOperationException("The saved OpenPOS database connection is empty.");

if (!Uri.TryCreate(serverConfiguration.ListenUrl, UriKind.Absolute, out var listenUri) ||
    listenUri.Scheme != Uri.UriSchemeHttp ||
    !Uri.IsLoopback(listenUri))
{
    throw new InvalidOperationException(
        "OpenPOS Server currently permits loopback HTTP only. LAN binding will be enabled after authentication and HTTPS are implemented.");
}

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(serverConfiguration.ListenUrl);

builder.Services.AddProblemDetails();
builder.Services.AddDbContext<OpenPosDbContext>(options =>
{
    options.UseNpgsql(serverConfiguration.DatabaseConnectionString, npgsql =>
        npgsql.MigrationsAssembly(typeof(OpenPosDbContext).Assembly.FullName));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new
{
    status = "online",
    service = "OpenPOS.Server",
    version = "0.1.0"
})).WithName("Health");

app.MapGet("/health/ready", async (OpenPosDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? Results.Ok(new { status = "ready", database = "connected" })
            : Results.Json(new { status = "not_ready", database = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception)
    {
        return Results.Json(new { status = "not_ready", database = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).WithName("Readiness");

app.MapGet("/api/v1", () => Results.Ok(new
{
    name = "OpenPOS",
    apiVersion = "v1",
    components = new[] { "server", "register", "terminal" }
})).WithName("ApiInfo");

app.MapProductEndpoints();
app.MapCategoryEndpoints();

await app.StartAsync();
Console.WriteLine();
Console.WriteLine("OPENPOS SERVER IS RUNNING");
Console.WriteLine($"Web console: {serverConfiguration.ListenUrl}");
Console.WriteLine("Press Ctrl+C to stop the server.");
await app.WaitForShutdownAsync();

public partial class Program { }
