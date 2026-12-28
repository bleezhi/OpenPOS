using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using OpenPOS.Server.Configuration;
using OpenPOS.Server.Data;
using OpenPOS.Server.Endpoints;
using OpenPOS.Server.Security;

var configurationStore = new ServerConfigurationStore();
ServerConfiguration serverConfiguration;
if (configurationStore.Exists) serverConfiguration = configurationStore.Load();
else if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENPOS_DATABASE")))
{
    var environmentUrl = Environment.GetEnvironmentVariable("OPENPOS_URL") ?? "http://127.0.0.1:8765";
    if (!Uri.TryCreate(environmentUrl, UriKind.Absolute, out var environmentUri) || environmentUri is null || environmentUri.Scheme != Uri.UriSchemeHttp ||
        (!environmentUri.IsLoopback && environmentUri.Host != "0.0.0.0"))
        throw new InvalidOperationException("OPENPOS_URL must be a loopback URL or http://0.0.0.0:port.");
    var environmentConnection = Environment.GetEnvironmentVariable("OPENPOS_DATABASE")!;
    var setupOptions = new DbContextOptionsBuilder<OpenPosDbContext>().UseNpgsql(environmentConnection).ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)).Options;
    await using (var setupDb = new OpenPosDbContext(setupOptions)) await setupDb.Database.MigrateAsync();
    serverConfiguration = new ServerConfiguration { DatabaseConnectionString = environmentConnection, ListenUrl = environmentUrl, AllowInsecureLan = environmentUri!.Host == "0.0.0.0" };
    configurationStore.Save(serverConfiguration);
}
else serverConfiguration = await new ServerSetupWizard(configurationStore).RunAsync();

if (string.IsNullOrWhiteSpace(serverConfiguration.DatabaseConnectionString)) throw new InvalidOperationException("The saved OpenPOS database connection is empty.");
if (string.IsNullOrWhiteSpace(serverConfiguration.JwtSigningKey))
{
    serverConfiguration.JwtSigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    configurationStore.Save(serverConfiguration);
}
if (!Uri.TryCreate(serverConfiguration.ListenUrl, UriKind.Absolute, out var listenUri) || listenUri is null || listenUri.Scheme != Uri.UriSchemeHttp ||
    (!listenUri.IsLoopback && !(listenUri.Host == "0.0.0.0" && serverConfiguration.AllowInsecureLan)))
    throw new InvalidOperationException("LAN binding requires explicit trusted-LAN opt-in in the setup wizard.");

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(serverConfiguration.ListenUrl);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<TokenService>(_ =>
{
    var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["OpenPOS:JwtSigningKey"] = serverConfiguration.JwtSigningKey }).Build();
    return new TokenService(config);
});
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(serverConfiguration.JwtSigningKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = "OpenPOS", ValidateAudience = true, ValidAudience = "OpenPOS.Client",
        ValidateIssuerSigningKey = true, IssuerSigningKey = signingKey, ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization(options => options.AddPolicy("AdminOnly", policy => policy.RequireRole("admin")));
builder.Services.AddDbContext<OpenPosDbContext>(options => options.UseNpgsql(serverConfiguration.DatabaseConnectionString,
    npgsql => npgsql.MigrationsAssembly(typeof(OpenPosDbContext).Assembly.FullName)).ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))));

var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "online", service = "OpenPOS.Server", version = "0.2.0" }));
app.MapGet("/health/ready", async (OpenPosDbContext db, CancellationToken ct) =>
{
    try { return await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ready", database = "connected" }) : Results.Json(new { status = "not_ready" }, statusCode: 503); }
    catch { return Results.Json(new { status = "not_ready" }, statusCode: 503); }
});
app.MapGet("/api/v1", () => Results.Ok(new { name = "OpenPOS", apiVersion = "v1", components = new[] { "server", "register", "terminal", "self-checkout" } }));
app.MapProductEndpoints();
app.MapCategoryEndpoints();
app.MapRetailEndpoints();
await app.StartAsync();
Console.WriteLine();
Console.WriteLine("OPENPOS SERVER IS RUNNING");
Console.WriteLine($"Web console: {serverConfiguration.ListenUrl}");
Console.WriteLine("Press Ctrl+C to stop the server.");
await app.WaitForShutdownAsync();
public partial class Program { }