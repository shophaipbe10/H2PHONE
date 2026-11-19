using System.Text;
using H2PHONE.Core.Services.Files;

namespace H2PHONE.Core.Services.Proxy;

public sealed class ProxyHistoryService
{
    public static ProxyHistoryService Default { get; } = new(AppStoragePathService.Default);

    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _historyNormalized;

    public ProxyHistoryService(AppStoragePathService storage)
    {
        _filePath = storage.GetPath("Proxy", "proxy-history.txt");
    }

    public string FilePath => _filePath;

    public async Task AppendAsync(string proxy, CancellationToken cancellationToken = default)
    {
        string value = NormalizeHost(proxy);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            await EnsureHostOnlyAsync(cancellationToken);
            await File.AppendAllTextAsync(_filePath, value + Environment.NewLine, Encoding.UTF8, cancellationToken);
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> TryAppendNewHostAsync(string proxy, CancellationToken cancellationToken = default)
    {
        string value = NormalizeHost(proxy);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            await EnsureHostOnlyAsync(cancellationToken);
            if (File.Exists(_filePath) && File.ReadLines(_filePath)
                .Any(line => string.Equals(line.Trim(), value, StringComparison.Ordinal)))
                return false;

            await File.AppendAllTextAsync(_filePath, value + Environment.NewLine, Encoding.UTF8, cancellationToken);
            return true;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> IsDuplicateAsync(string proxy, CancellationToken cancellationToken = default)
    {
        string value = NormalizeHost(proxy);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_filePath)) return false;
            await EnsureHostOnlyAsync(cancellationToken);
            int matches = 0;
            foreach (string line in File.ReadLines(_filePath))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.Equals(line.Trim(), value, StringComparison.Ordinal) && ++matches > 1)
                    return true;
            }
            return false;
        }
        finally { _gate.Release(); }
    }

    private async Task EnsureHostOnlyAsync(CancellationToken cancellationToken)
    {
        if (_historyNormalized || !File.Exists(_filePath)) return;
        string[] lines = await File.ReadAllLinesAsync(_filePath, cancellationToken);
        string[] hosts = lines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(NormalizeHost).ToArray();
        if (!lines.SequenceEqual(hosts, StringComparer.Ordinal))
        {
            string temporaryPath = _filePath + ".tmp";
            await File.WriteAllLinesAsync(temporaryPath, hosts, Encoding.UTF8, cancellationToken);
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        _historyNormalized = true;
    }

    private static string NormalizeHost(string proxy)
    {
        string value = proxy.Trim();
        if (value.Length == 0 || value.Contains('\r') || value.Contains('\n'))
            throw new ArgumentException("Proxy không hợp lệ để lưu lịch sử", nameof(proxy));
        if (value.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) || string.IsNullOrWhiteSpace(uri.Host))
                throw new ArgumentException("Proxy không có host hợp lệ", nameof(proxy));
            return uri.Host.ToLowerInvariant();
        }
        int credentialsEnd = value.LastIndexOf('@');
        if (credentialsEnd >= 0) value = value[(credentialsEnd + 1)..];
        if (value.StartsWith('['))
        {
            int closingBracket = value.IndexOf(']');
            if (closingBracket > 1) return value[1..closingBracket].ToLowerInvariant();
        }
        int portSeparator = value.IndexOf(':');
        string host = (portSeparator < 0 ? value : value[..portSeparator]).Trim();
        if (host.Length == 0) throw new ArgumentException("Proxy không có host hợp lệ", nameof(proxy));
        return host.ToLowerInvariant();
    }
}
