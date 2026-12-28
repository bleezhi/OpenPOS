using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace OpenPOS.SelfCheckout;

public sealed class SelfCheckoutView : UserControl
{
    private readonly TextBox _address = new() { Watermark = "192.168.1.20:8765 OR https://pos.example.com/store1", FontSize = 18 };
    private readonly TextBox _port = new() { Text = "8765", FontSize = 16 };
    private readonly TextBlock _status = new() { Text = "Searching this device and local network…", FontSize = 18, TextWrapping = TextWrapping.Wrap };
    private readonly Avalonia.Controls.Button _scan = new() { Content = "FIND OPENPOS SERVER", Height = 58, FontSize = 18 };
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(2) };
    private readonly TextBox _registerId = new() { Watermark = "Register ID from administrator", FontSize = 15 };
    private readonly TextBox _registrationToken = new() { Watermark = "One-time registration token", FontSize = 15 };
    private string? _serverBaseUrl;

    public SelfCheckoutView()
    {
        Background = Brush.Parse("#101820");
        Foreground = Brushes.White;
        var title = new TextBlock { Text = "OPENPOS  /  SELF-CHECKOUT", FontSize = 26, FontWeight = FontWeight.Bold };
        var subtitle = new TextBlock { Text = "SERVER DISCOVERY AND REGISTRATION", FontSize = 13, Foreground = Brush.Parse("#9FB3C8") };
        var manual = new Avalonia.Controls.Button { Content = "CONNECT MANUALLY", Height = 48, FontSize = 16 };
        var pair = new Avalonia.Controls.Button { Content = "PAIR THIS DEVICE", Height = 48, FontSize = 16 };
        pair.Click += async (_, _) => await PairAsync();
        _scan.Click += async (_, _) => await DiscoverAsync();
        manual.Click += async (_, _) => await CheckManualAsync();
        Content = new StackPanel
        {
            Margin = new Thickness(30), Spacing = 18,
            Children = { title, subtitle, new Border { Height = 1, Background = Brush.Parse("#34506A") },
                _status, new TextBlock { Text = "Server TCP port to discover", FontSize = 15 }, _port, _scan, new TextBlock { Text = "Manual registration / server address", FontSize = 15 },
                _address, manual, _registerId, _registrationToken, pair,
                new TextBlock { Text = "Accepted: hostname:port, IP:port, or https://domain/optional-name", FontSize = 12, Foreground = Brush.Parse("#9FB3C8"), TextWrapping = TextWrapping.Wrap } }
        };
        AttachedToVisualTree += async (_, _) => await DiscoverAsync();
    }

    private async Task DiscoverAsync()
    {
        _scan.IsEnabled = false;
        _status.Text = "Checking localhost and nearby IPv4 addresses…";
        try
        {
            if (!int.TryParse(_port.Text, out var port) || port < 1 || port > 65535) { _status.Text = "Enter a valid TCP port (1–65535)."; return; }
            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "http://127.0.0.1:" + port };
            foreach (var address in NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && a.IPv4Mask is not null))
            {
                var ip = address.Address.GetAddressBytes();
                var mask = address.IPv4Mask!.GetAddressBytes();
                var network = new byte[4];
                for (var i = 0; i < 4; i++) network[i] = (byte)(ip[i] & mask[i]);
                var prefix = mask.Sum(b => Convert.ToString(b, 2).Count(c => c == '1'));
                if (prefix < 24 || prefix > 30) continue;
                var count = 1 << (32 - prefix);
                if (count > 256) continue;
                for (var host = 1; host < count - 1; host++)
                {
                    var bytes = network.ToArray();
                    var value = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
                    value += (uint)host;
                    var candidate = new IPAddress(new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value });
                    candidates.Add("http://" + candidate + ":" + port);
                }
            }

            var results = await Task.WhenAll(candidates.Select(async candidate => (Candidate: candidate, Found: await IsOpenPosAsync(candidate))));
            var match = results.FirstOrDefault(x => x.Found).Candidate;
            if (match is not null)
            {
                _address.Text = match;
                _serverBaseUrl = match;
                _status.Text = "OPENPOS SERVER FOUND: " + match + "\nEnter the register ID and one-time token to pair.";
                return;
            }
            _status.Text = "No OpenPOS server was found on localhost or the local network. Manual registration is required. Enter domain/IP:port or https://domain/optional-name.";
        }
        catch (Exception ex) { _status.Text = "Discovery failed: " + ex.Message + "\nManual registration is required."; }
        finally { _scan.IsEnabled = true; }
    }

    private async Task CheckManualAsync()
    {
        try
        {
            var raw = _address.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(raw)) { _status.Text = "Enter a server address first."; return; }
            var uri = Normalize(raw);
            _status.Text = "Checking " + uri + " …";
            if (await IsOpenPosAsync(uri))
            {
                _serverBaseUrl = uri;
                _status.Text = "OPENPOS SERVER REACHABLE: " + uri + "\nEnter the register ID and one-time token to pair.";
            }
            else _status.Text = "Server not found at this address. Check the hostname, port, path and network.";
        }
        catch (Exception ex) { _status.Text = "Invalid address: " + ex.Message; }
    }

    private async Task PairAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_serverBaseUrl)) { _status.Text = "Find or connect to a server first."; return; }
            if (!Guid.TryParse(_registerId.Text, out var registerId) || string.IsNullOrWhiteSpace(_registrationToken.Text))
            { _status.Text = "A valid register ID and one-time registration token are required."; return; }
            _status.Text = "Registering this self-checkout…";
            using var response = await _http.PostAsJsonAsync(_serverBaseUrl.TrimEnd('/') + "/api/v1/registers/claim", new { registerId, registrationToken = _registrationToken.Text });
            var body = await response.Content.ReadAsStringAsync();
            _status.Text = response.IsSuccessStatusCode ? "DEVICE REGISTERED SUCCESSFULLY. " + body : "Registration failed (" + (int)response.StatusCode + "): " + body;
            if (response.IsSuccessStatusCode) _registrationToken.Text = "";
        }
        catch (Exception ex) { _status.Text = "Registration failed: " + ex.Message; }
    }

    private async Task<bool> IsOpenPosAsync(string baseUrl)
    {
        try
        {
            using var response = await _http.GetAsync(baseUrl.TrimEnd('/') + "/health/ready");
            if (!response.IsSuccessStatusCode) return false;
            var body = await response.Content.ReadAsStringAsync();
            return body.Contains("ready", StringComparison.OrdinalIgnoreCase) || body.Contains("connected", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    private static string Normalize(string input)
    {
        var value = input.Contains("://", StringComparison.Ordinal) ? input : "http://" + input;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https") || string.IsNullOrWhiteSpace(uri.Host))
            throw new FormatException("Use hostname:port, IP:port, or an HTTP(S) URL.");
        return uri.ToString().TrimEnd('/');
    }
}

public sealed class SelfCheckoutWindow : Window
{
    public SelfCheckoutWindow()
    {
        Title = "OpenPOS Self-Checkout";
        Width = 760; Height = 520; MinWidth = 420; MinHeight = 420;
        Content = new SelfCheckoutView();
    }
}