var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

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

app.MapGet("/api/v1", () => Results.Ok(new
{
    name = "OpenPOS",
    apiVersion = "v1",
    components = new[] { "server", "register", "terminal" }
})).WithName("ApiInfo");

app.Run();
