using Microsoft.EntityFrameworkCore;
using OpenPOS.Server.Configuration;
using OpenPOS.Server.Data;
using OpenPOS.Server.Endpoints;

var configurationStore = new ServerConfigurationStore();
ServerConfiguration? savedConfiguration = configurationStore.Exists
    ? configurationStore.Load()
    : null;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(
    savedConfiguration?.ListenUrl ??
    builder.Configuration["Urls"] ??
    "http://127.0.0.1:8765");

builder.Services.AddProblemDetails();
builder.Services.AddDbContext<OpenPosDbContext>(options =>
{
    var connectionString =
        savedConfiguration?.DatabaseConnectionString ??
        builder.Configuration.GetConnectionString("OpenPOS") ??
        Environment.GetEnvironmentVariable("OPENPOS_DATABASE") ??
        "Host=localhost;Port=5432;Database=openpos;Username=openpos";

    options.UseNpgsql(connectionString, npgsql =>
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

app.Run();

public partial class Program { }
