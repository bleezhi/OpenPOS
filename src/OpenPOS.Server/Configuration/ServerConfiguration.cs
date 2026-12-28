namespace OpenPOS.Server.Configuration;

/// <summary>Settings persisted by first-run setup. Never log this object.</summary>
public sealed class ServerConfiguration
{
    public string DatabaseConnectionString { get; set; } = string.Empty;
    public string ListenUrl { get; set; } = "http://127.0.0.1:8765";
    public string JwtSigningKey { get; set; } = string.Empty;
    public bool AllowInsecureLan { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}