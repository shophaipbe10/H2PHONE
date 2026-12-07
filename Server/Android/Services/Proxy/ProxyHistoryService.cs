using System.Net;
using System.Text.Json;
using System.Collections.Concurrent;
using H2.Server.Android.Services.Files;
using H2.Server.Android.Models.ProviderConfig;
using H2.Server.Android.Services.ProviderConfig;
using H2.Server.Android.Enums;

namespace H2.Server.Android.Services.Proxy;

public sealed record ProxyHistoryEntry(string Ip, string Provider, string Isp, string City, string Region, string Country, DateTimeOffset CreatedAt)
{
    public bool GeoLookupAttempted { get; init; }
}

public sealed class ProxyHistoryService
{
    public static ProxyHistoryService Default { get; } = new(AppStoragePathService.Default);
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly ProviderConfigSqliteService ConfigStore = new();
    private readonly string _directory;
    private readonly string _legacyPath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly HashSet<string> _hosts = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<DateOnly, Task> _enrichmentTasks = new();
    private bool _loaded;

    public ProxyHistoryService(AppStoragePathService storage)
    {
        _directory = storage.GetDirectoryPath("Proxy");
        _legacyPath = storage.GetPath("Proxy", "proxy-history.txt");
    }

    public string FilePath => PathFor(DateOnly.FromDateTime(DateTime.Now));

    public Task AppendAsync(string proxy, CancellationToken cancellationToken = default) => AppendAsync(proxy, "", cancellationToken);
    public async Task AppendAsync(string proxy, string provider, CancellationToken cancellationToken = default)
    {
        string host = NormalizeHost(proxy);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureLoadedAsync(cancellationToken);
            await WriteAsync(await CreateEntryAsync(host, provider, cancellationToken), cancellationToken);
            _hosts.Add(host);
        }
        finally { _gate.Release(); }
    }

    public Task<bool> TryAppendNewHostAsync(string proxy, CancellationToken cancellationToken = default) =>
        TryAppendNewHostAsync(proxy, "", cancellationToken);

    public async Task<bool> TryAppendNewHostAsync(string proxy, string provider, CancellationToken cancellationToken = default)
    {
        string host = NormalizeHost(proxy);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureLoadedAsync(cancellationToken);
            if (_hosts.Contains(host)) return false;
            await WriteAsync(await CreateEntryAsync(host, provider, cancellationToken), cancellationToken);
            _hosts.Add(host);
            return true;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> IsDuplicateAsync(string proxy, CancellationToken cancellationToken = default)
    {
        string host = NormalizeHost(proxy);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureLoadedAsync(cancellationToken);
            return (await ReadAllAsync(cancellationToken)).Count(entry => entry.Ip.Equals(host, StringComparison.OrdinalIgnoreCase)) > 1;
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<ProxyHistoryEntry>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureLoadedAsync(cancellationToken);
            var entries = await ReadFileAsync(PathFor(date), cancellationToken);
            if (entries.Any(entry => !entry.GeoLookupAttempted && ShouldLookup(entry.Ip)))
                _ = _enrichmentTasks.GetOrAdd(date, day => Task.Run(() => EnrichDateAsync(day)));
            return entries;
        }
        finally { _gate.Release(); }
    }

    public async Task RetryGeoLookupAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await EnsureLoadedAsync(cancellationToken);
            string path = PathFor(date);
            var entries = await ReadFileAsync(path, cancellationToken);
            if (entries.Count == 0) return;
            for (int index = 0; index < entries.Count; index++)
                if (string.IsNullOrWhiteSpace(entries[index].Isp) ||
                    (string.IsNullOrWhiteSpace(entries[index].City) && string.IsNullOrWhiteSpace(entries[index].Country)))
                    entries[index] = entries[index] with { GeoLookupAttempted = false };
            await SaveFileAsync(path, entries, cancellationToken);
        }
        finally { _gate.Release(); }
        _ = _enrichmentTasks.GetOrAdd(date, day => Task.Run(() => EnrichDateAsync(day)));
    }

    private async Task EnsureLoadedAsync(CancellationToken token)
    {
        if (_loaded) return;
        Directory.CreateDirectory(_directory);
        foreach (var entry in await ReadAllAsync(token)) _hosts.Add(entry.Ip);
        if (File.Exists(_legacyPath))
        {
            var lines = (await File.ReadAllLinesAsync(_legacyPath, token)).Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
            await DistributeLegacyAsync(lines.Select(NormalizeHost).ToArray(), DateOnly.FromDateTime(File.GetLastWriteTime(_legacyPath)), token);
            File.Move(_legacyPath, _legacyPath + ".migrated", true);
            await File.WriteAllTextAsync(_legacyPath + ".split-5-days", "", token);
            await File.WriteAllTextAsync(_legacyPath + ".chronological-5-days", "", token);
            foreach (var line in lines) _hosts.Add(NormalizeHost(line));
        }
        await SplitPreviouslyMigratedAsync(token);
        await CorrectPreviouslySplitOrderAsync(token);
        _loaded = true;
    }

    private async Task DistributeLegacyAsync(string[] hosts, DateOnly lastDate, CancellationToken token)
    {
        for (int day = 0; day < 5; day++)
        {
            var date = lastDate.AddDays(day - 4);
            string path = PathFor(date);
            var entries = await ReadFileAsync(path, token);
            for (int index = 0; index < hosts.Length; index++)
            {
                if (DayIndex(index, hosts.Length) != day) continue;
                entries.Add(new(hosts[index], "", "", "", "", "", new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeZoneInfo.Local.GetUtcOffset(date.ToDateTime(new TimeOnly(12, 0))))));
            }
            if (entries.Count > 0) await SaveFileAsync(path, entries, token);
        }
    }

    private static int DayIndex(int index, int count) => (int)Math.Min(4, ((long)(index + 1) * 5 - 1) / count);

    private async Task SplitPreviouslyMigratedAsync(CancellationToken token)
    {
        string backup = _legacyPath + ".migrated";
        string marker = _legacyPath + ".split-5-days";
        if (!File.Exists(backup) || File.Exists(marker)) return;
        string[] hosts = (await File.ReadAllLinesAsync(backup, token))
            .Where(line => !string.IsNullOrWhiteSpace(line)).Select(NormalizeHost).ToArray();
        if (hosts.Length == 0) { await File.WriteAllTextAsync(marker, "", token); return; }
        var date = DateOnly.FromDateTime(File.GetLastWriteTime(backup));
        string path = PathFor(date);
        var entries = await ReadFileAsync(path, token);
        var oldTime = File.GetLastWriteTime(backup);
        var migrated = entries.Where(entry => string.IsNullOrEmpty(entry.Provider) &&
            Math.Abs((entry.CreatedAt.LocalDateTime - oldTime).TotalSeconds) < 2).Take(hosts.Length).ToList();
        if (migrated.Count == hosts.Length)
        {
            foreach (var entry in migrated) entries.Remove(entry);
            await SaveFileAsync(path, entries, token);
            await DistributeLegacyAsync(hosts, date, token);
            await File.WriteAllTextAsync(_legacyPath + ".chronological-5-days", "", token);
        }
        await File.WriteAllTextAsync(marker, "", token);
    }

    private async Task CorrectPreviouslySplitOrderAsync(CancellationToken token)
    {
        string backup = _legacyPath + ".migrated";
        string marker = _legacyPath + ".chronological-5-days";
        if (!File.Exists(backup) || File.Exists(marker)) return;
        string[] hosts = (await File.ReadAllLinesAsync(backup, token))
            .Where(line => !string.IsNullOrWhiteSpace(line)).Select(NormalizeHost).ToArray();
        if (hosts.Length == 0) { await File.WriteAllTextAsync(marker, "", token); return; }
        DateOnly lastDate = DateOnly.FromDateTime(File.GetLastWriteTime(backup));
        var files = new Dictionary<string, List<ProxyHistoryEntry>>();
        for (int day = 0; day < 5; day++)
        {
            string path = PathFor(lastDate.AddDays(day - 4));
            files[path] = await ReadFileAsync(path, token);
        }
        var candidates = files.SelectMany(file => file.Value
            .Where(entry => string.IsNullOrEmpty(entry.Provider) && entry.CreatedAt.LocalDateTime.TimeOfDay == TimeSpan.FromHours(12))
            .Select(entry => (file.Key, Entry: entry))).ToList();
        var ordered = new List<ProxyHistoryEntry>();
        foreach (string host in hosts)
        {
            int index = candidates.FindIndex(item => item.Entry.Ip.Equals(host, StringComparison.OrdinalIgnoreCase));
            if (index < 0) return;
            var selected = candidates[index];
            candidates.RemoveAt(index);
            files[selected.Key].Remove(selected.Entry);
            ordered.Add(selected.Entry);
        }
        for (int index = 0; index < ordered.Count; index++)
        {
            var date = lastDate.AddDays(DayIndex(index, ordered.Count) - 4);
            DateTime localTime = date.ToDateTime(new TimeOnly(12, 0));
            files[PathFor(date)].Add(ordered[index] with
            {
                CreatedAt = new DateTimeOffset(localTime, TimeZoneInfo.Local.GetUtcOffset(localTime))
            });
        }
        foreach (var file in files)
            if (file.Value.Count > 0) await SaveFileAsync(file.Key, file.Value, token);
            else if (File.Exists(file.Key)) File.Delete(file.Key);
        await File.WriteAllTextAsync(marker, "", token);
    }

    private async Task<List<ProxyHistoryEntry>> ReadAllAsync(CancellationToken token)
    {
        var result = new List<ProxyHistoryEntry>();
        foreach (var path in Directory.EnumerateFiles(_directory, "proxy-history-????-??-??.json"))
            result.AddRange(await ReadFileAsync(path, token));
        return result;
    }

    private static async Task<List<ProxyHistoryEntry>> ReadFileAsync(string path, CancellationToken token) =>
        File.Exists(path) ? JsonSerializer.Deserialize<List<ProxyHistoryEntry>>(await File.ReadAllTextAsync(path, token)) ?? [] : [];

    private async Task WriteAsync(ProxyHistoryEntry entry, CancellationToken token)
    {
        string path = PathFor(DateOnly.FromDateTime(entry.CreatedAt.LocalDateTime));
        var entries = await ReadFileAsync(path, token);
        entries.Add(entry);
        await SaveFileAsync(path, entries, token);
    }

    private static async Task SaveFileAsync(string path, List<ProxyHistoryEntry> entries, CancellationToken token)
    {
        string temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }), token);
        File.Move(temp, path, true);
    }

    private string PathFor(DateOnly date) => Path.Combine(_directory, $"proxy-history-{date:yyyy-MM-dd}.json");

    private async Task EnrichDateAsync(DateOnly date)
    {
        try
        {
            while (true)
            {
                List<string> hosts;
                await _gate.WaitAsync();
                try
                {
                    hosts = (await ReadFileAsync(PathFor(date), CancellationToken.None))
                        .Where(entry => !entry.GeoLookupAttempted && ShouldLookup(entry.Ip)).Select(entry => entry.Ip)
                        .Distinct(StringComparer.OrdinalIgnoreCase).Take(20).ToList();
                }
                finally { _gate.Release(); }
                if (hosts.Count == 0) return;

                using var limit = new SemaphoreSlim(4);
                var lookups = await Task.WhenAll(hosts.Select(async host =>
                {
                    await limit.WaitAsync();
                    try { return (Host: host, Geo: await LookupGeoAsync(host, CancellationToken.None)); }
                    finally { limit.Release(); }
                }));
                var byHost = lookups.ToDictionary(item => item.Host, item => item.Geo, StringComparer.OrdinalIgnoreCase);
                await _gate.WaitAsync();
                try
                {
                    string path = PathFor(date);
                    var entries = await ReadFileAsync(path, CancellationToken.None);
                    for (int index = 0; index < entries.Count; index++)
                    {
                        var entry = entries[index];
                        if (entry.GeoLookupAttempted || !byHost.TryGetValue(entry.Ip, out var geo)) continue;
                        entries[index] = entry with
                        {
                            Isp = geo?.Isp ?? entry.Isp,
                            City = geo?.Location ?? entry.City,
                            Region = geo?.Province ?? entry.Region,
                            GeoLookupAttempted = true
                        };
                    }
                    await SaveFileAsync(path, entries, CancellationToken.None);
                }
                finally { _gate.Release(); }
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceWarning($"Proxy geolocation lookup failed: {exception.Message}");
        }
        finally { _enrichmentTasks.TryRemove(date, out _); }
    }

    private static async Task<ProxyHistoryEntry> CreateEntryAsync(string host, string provider, CancellationToken token)
    {
        var entry = new ProxyHistoryEntry(host, provider, "", "", "", "", DateTimeOffset.Now) { GeoLookupAttempted = true };
        var geo = await LookupGeoAsync(host, token);
        return geo is null ? entry : entry with
        {
            Isp = geo.Isp ?? "", City = geo.Location ?? "", Region = geo.Province ?? ""
        };
    }

    private static async Task<GeoResponse?> LookupGeoAsync(string host, CancellationToken token)
    {
        if (!ShouldLookup(host)) return null;
        IpLookupSettings settings;
        try { settings = (await ConfigStore.GetProviderConfigAsync()).IpLookup ?? new(); }
        catch { return null; }
        IpLookupProvider? activeProvider = (settings.Providers ?? [])
            .Where(item => item.Enabled).OrderBy(item => item.Priority).FirstOrDefault();
        IpLookupProvider provider = activeProvider ?? new IpLookupProvider
        {
            Name = "IP-API Pro",
            BaseUrl = string.Empty,
            Url = Constants.URL_CHECK_PROXY.URL_CHECK_BY_IP
                .Replace("http://", "https://", StringComparison.OrdinalIgnoreCase)
                .Replace("{0}", "{{host}}", StringComparison.Ordinal) + "&fields=status,isp,city,regionName,country",
            Method = "GET",
            Body = string.Empty,
            IspPath = "isp",
            LocationPaths = "city\nregionName\ncountry"
        };
        try
        {
            string url = provider.Url
                .Replace("{{baseUrl}}", provider.BaseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
                .Replace("{{host}}", Uri.EscapeDataString(host), StringComparison.OrdinalIgnoreCase);
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) return null;
            using var request = new HttpRequestMessage(
                string.Equals(provider.Method, "POST", StringComparison.OrdinalIgnoreCase) ? HttpMethod.Post : HttpMethod.Get, uri);
            string Expand(string value) => value
                .Replace("{{baseUrl}}", provider.BaseUrl.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
                .Replace("{{host}}", host, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(provider.BearerToken))
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Expand(provider.BearerToken));
            if (request.Method == HttpMethod.Post)
                request.Content = new StringContent(Expand(provider.Body),
                    System.Text.Encoding.UTF8, "application/json");
            if (!string.IsNullOrWhiteSpace(provider.Headers))
            {
                var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(Expand(provider.Headers));
                if (headers is not null)
                    foreach (var (name, value) in headers)
                        if (!request.Headers.TryAddWithoutValidation(name, value))
                            request.Content?.Headers.TryAddWithoutValidation(name, value);
            }
            using var response = await Http.SendAsync(request, token);
            if (!response.IsSuccessStatusCode) return null;
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(token), cancellationToken: token);
            string isp = ReadPath(json.RootElement, provider.IspPath, host);
            string province = string.IsNullOrWhiteSpace(provider.ProvincePath) ? string.Empty
                : ReadPath(json.RootElement, provider.ProvincePath, host);
            string location = string.Join(provider.LocationSeparator, provider.LocationPaths
                .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(path => ReadPath(json.RootElement, path, host)).Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase));
            return string.IsNullOrWhiteSpace(isp) && string.IsNullOrWhiteSpace(location) && string.IsNullOrWhiteSpace(province)
                ? null : new GeoResponse(isp, location, province);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch { return null; }
    }

    private static bool ShouldLookup(string host) => IPAddress.TryParse(host, out var ip) && IsPublic(ip);

    private static bool IsPublic(IPAddress ip)
    {
        var b = ip.GetAddressBytes();
        return b.Length == 4 && !IPAddress.IsLoopback(ip) && b[0] < 224 &&
            b[0] is not (0 or 10 or 127) &&
            !(b[0] == 100 && b[1] is >= 64 and <= 127) &&
            !(b[0] == 172 && b[1] is >= 16 and <= 31) &&
            !(b[0] == 192 && b[1] == 168) &&
            !(b[0] == 192 && b[1] == 0 && b[2] == 2) &&
            !(b[0] == 198 && b[1] == 51 && b[2] == 100) &&
            !(b[0] == 203 && b[1] == 0 && b[2] == 113) &&
            !(b[0] == 198 && b[1] is 18 or 19) &&
            !(b[0] == 169 && b[1] == 254);
    }

    private static string ReadPath(JsonElement root, string path, string host)
    {
        JsonElement current = root;
        foreach (string segment in path.Split('.', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string property = segment.Equals("{{host}}", StringComparison.OrdinalIgnoreCase) ? host : segment;
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(property, out current)) return string.Empty;
        }
        return current.ValueKind == JsonValueKind.String ? current.GetString() ?? string.Empty : string.Empty;
    }

    private sealed record GeoResponse(string Isp, string Location, string Province);

    private static string NormalizeHost(string proxy)
    {
        string value = proxy.Trim();
        if (value.Length == 0 || value.Contains('\r') || value.Contains('\n')) throw new ArgumentException("Proxy không hợp lệ", nameof(proxy));
        if (value.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host)) throw new ArgumentException("Proxy không có host hợp lệ", nameof(proxy));
            return uri.Host.ToLowerInvariant();
        }
        int credentialsEnd = value.LastIndexOf('@');
        if (credentialsEnd >= 0) value = value[(credentialsEnd + 1)..];
        if (value.StartsWith('['))
        {
            int bracket = value.IndexOf(']');
            if (bracket > 1) return value[1..bracket].ToLowerInvariant();
        }
        string host = value.Split(':')[0].Trim();
        if (host.Length == 0) throw new ArgumentException("Proxy không có host hợp lệ", nameof(proxy));
        return host.ToLowerInvariant();
    }
}
