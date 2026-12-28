namespace OpenPOS.Server.Configuration;

/// <summary>
/// Settings persisted by the first-run server setup.
/// Keep secrets in this object; never log its contents.
/// </summary>
public sealed class ServerConfiguration
{
    public string DatabaseConnectionString { get; set; } = string.Empty;
    public string ListenUrl { get; set; } = "http://127.0.0.1:8765";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
