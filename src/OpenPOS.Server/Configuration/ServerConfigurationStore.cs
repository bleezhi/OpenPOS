using System.Security.Cryptography;
using System.Text.Json;

namespace OpenPOS.Server.Configuration;

/// <summary>
/// Stores server settings encrypted at rest. Windows uses the OS DPAPI scoped
/// to the current user. Other platforms use AES-256-GCM with a per-user key
/// file restricted to the current account.
/// </summary>
public sealed class ServerConfigurationStore
{
    private static readonly byte[] Magic = "OPSC"u8.ToArray();
    private const byte DpapiMode = 1;
    private const byte AesGcmMode = 2;
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly string _directory;
    private readonly string _configurationPath;
    private readonly string _keyPath;

    public ServerConfigurationStore(string? directory = null)
    {
        _directory = directory ?? GetDefaultDirectory();
        _configurationPath = Path.Combine(_directory, "config.dat");
        _keyPath = Path.Combine(_directory, "config.key");
    }

    public bool Exists => File.Exists(_configurationPath);

    public void Save(ServerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (string.IsNullOrWhiteSpace(configuration.DatabaseConnectionString))
            throw new ArgumentException("A database connection string is required.", nameof(configuration));

        Directory.CreateDirectory(_directory);
        RestrictDirectoryPermissions();

        var plaintext = JsonSerializer.SerializeToUtf8Bytes(configuration);
        var temporaryPath = _configurationPath + ".tmp";
        try
        {
            var protectedPayload = Protect(plaintext);
            try
            {
                WritePrivateFile(temporaryPath, protectedPayload);
                File.Move(temporaryPath, _configurationPath, overwrite: true);
                RestrictFilePermissions(_configurationPath);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(protectedPayload);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public ServerConfiguration Load()
    {
        if (!File.Exists(_configurationPath))
            throw new FileNotFoundException("OpenPOS Server has not been configured yet.", _configurationPath);

        var protectedPayload = File.ReadAllBytes(_configurationPath);
        var plaintext = Unprotect(protectedPayload);
        try
        {
            return JsonSerializer.Deserialize<ServerConfiguration>(plaintext)
                ?? throw new InvalidDataException("The OpenPOS server configuration is empty or invalid.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The OpenPOS server configuration could not be read.", exception);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
            CryptographicOperations.ZeroMemory(protectedPayload);
        }
    }

    private byte[] Protect(byte[] plaintext)
    {
        byte[] protectedPayload;
        byte mode;

        if (OperatingSystem.IsWindows())
        {
            protectedPayload = ProtectedData.Protect(
                plaintext,
                optionalEntropy: Magic,
                scope: DataProtectionScope.CurrentUser);
            mode = DpapiMode;
        }
        else
        {
            var key = GetOrCreateKey();
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[TagSize];
            try
            {
                using (var aes = new AesGcm(key, TagSize))
                    aes.Encrypt(nonce, plaintext, ciphertext, tag, Magic);

                var envelope = new byte[Magic.Length + 1 + NonceSize + TagSize + ciphertext.Length];
                var offset = 0;
                Magic.CopyTo(envelope, offset);
                offset += Magic.Length;
                envelope[offset++] = AesGcmMode;
                nonce.CopyTo(envelope, offset);
                offset += NonceSize;
                tag.CopyTo(envelope, offset);
                offset += TagSize;
                ciphertext.CopyTo(envelope, offset);
                return envelope;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(ciphertext);
                CryptographicOperations.ZeroMemory(nonce);
                CryptographicOperations.ZeroMemory(tag);
            }
        }

        var result = new byte[Magic.Length + 1 + protectedPayload.Length];
        Magic.CopyTo(result, 0);
        result[Magic.Length] = mode;
        protectedPayload.CopyTo(result, Magic.Length + 1);
        CryptographicOperations.ZeroMemory(protectedPayload);
        return result;
    }

    private byte[] Unprotect(byte[] envelope)
    {
        if (envelope.Length < Magic.Length + 1 ||
            !envelope.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new InvalidDataException("The OpenPOS configuration has an unknown format.");

        var mode = envelope[Magic.Length];
        var payload = envelope.AsSpan(Magic.Length + 1);

        if (mode == DpapiMode && OperatingSystem.IsWindows())
        {
            try
            {
                return ProtectedData.Unprotect(payload.ToArray(), Magic, DataProtectionScope.CurrentUser);
            }
            catch (CryptographicException exception)
            {
                throw new CryptographicException(
                    "This configuration was protected for a different Windows user or installation, or it has been modified.",
                    exception);
            }
        }

        if (mode == AesGcmMode && !OperatingSystem.IsWindows())
        {
            if (payload.Length < NonceSize + TagSize)
                throw new InvalidDataException("The encrypted OpenPOS configuration is truncated.");

            var key = GetOrCreateKey();
            var nonce = payload[..NonceSize];
            var tag = payload.Slice(NonceSize, TagSize);
            var ciphertext = payload[(NonceSize + TagSize)..];
            var plaintext = new byte[ciphertext.Length];
            try
            {
                using var aes = new AesGcm(key, TagSize);
                aes.Decrypt(nonce, ciphertext, tag, plaintext, Magic);
                return plaintext;
            }
            catch (CryptographicException exception)
            {
                CryptographicOperations.ZeroMemory(plaintext);
                throw new CryptographicException(
                    "The OpenPOS configuration cannot be decrypted. Its key may be missing or the file may have been modified.",
                    exception);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        throw new PlatformNotSupportedException(
            "This OpenPOS configuration was encrypted on a different platform and cannot be opened here.");
    }

    private byte[] GetOrCreateKey()
    {
        if (File.Exists(_keyPath))
        {
            var existing = File.ReadAllBytes(_keyPath);
            ValidateKey(existing);
            RestrictFilePermissions(_keyPath);
            return existing;
        }

        var generated = RandomNumberGenerator.GetBytes(KeySize);
        try
        {
            using var stream = new FileStream(_keyPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(generated);
            stream.Flush(flushToDisk: true);
            RestrictFilePermissions(_keyPath);
            return generated.ToArray();
        }
        catch (IOException) when (File.Exists(_keyPath))
        {
            var existing = File.ReadAllBytes(_keyPath);
            ValidateKey(existing);
            RestrictFilePermissions(_keyPath);
            return existing;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(generated);
        }
    }

    private static void ValidateKey(byte[] key)
    {
        if (key.Length != KeySize)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new CryptographicException("The OpenPOS configuration key has an invalid length.");
        }
    }

    private static void WritePrivateFile(string path, byte[] contents)
    {
        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(contents);
            stream.Flush(flushToDisk: true);
        }
        RestrictFilePermissions(path);
    }

    private void RestrictDirectoryPermissions()
    {
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(_directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    private static void RestrictFilePermissions(string path)
    {
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    private static string GetDefaultDirectory()
    {
        if (OperatingSystem.IsWindows())
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OpenPOS",
                "Server");

        var configHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        var root = string.IsNullOrWhiteSpace(configHome)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config")
            : configHome;
        return Path.Combine(root, "openpos", "server");
    }
}
