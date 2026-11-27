using System.Text.Json;
using H2PHONE.Core.Enums;
using H2PHONE.Core.Services.Android;
using H2PHONE.Core.Models.ProviderConfig;
using H2PHONE.Core.Services.Files;
using H2PHONE.Core.Services.WorkFlow;
using H2PHONE.Core.Services.Box;
using H2PHONE.Core.Models.WorkFlow;
using H2PHONE.Core.Requests.WorkFlow;
using H2PHONE.Core.Services.Notifications;
using H2PHONE.Core.Services.WorkFlow.Helpers;
using H2PHONE.Core.Services.Proxy;
using System.Net;
using System.Net.Sockets;
using System.Text;

var phoneAttempts = new List<string>();
Check(ADBService.IsCurrentDeviceVisible(DeviceStatus.Recovery, PhoneType.Unknow),
    "A recovery device must remain visible when its phone type cannot be read");
Check(!ADBService.IsCurrentDeviceVisible(DeviceStatus.Online, PhoneType.Unknow),
    "An unrecognized Android device must keep the existing filtering behavior");
var phoneProviders = new List<PhoneProvider>
{
    new() { Id = "first", Name = "First" },
    new() { Id = "second", Name = "Second" }
};
var (phoneResult, phoneProvider) = await WorkflowVariableService.ExecuteProvidersAsync(
    phoneProviders,
    provider =>
    {
        phoneAttempts.Add(provider.Id);
        return provider.Id == "first"
            ? Task.FromException<string>(new Exception("API failed"))
            : Task.FromResult("phone acquired");
    },
    (_, _) => Task.FromResult(false),
    continueAfterFailure: true);
Check(phoneResult == "phone acquired" && phoneProvider.Id == "second" &&
    phoneAttempts.SequenceEqual(new[] { "first", "second" }),
    "Phone lookup must try the next enabled provider before falling back to the default workflow");
phoneAttempts.Clear();
try
{
    await WorkflowVariableService.ExecuteProvidersAsync<PhoneProvider, string>(
        phoneProviders,
        provider =>
        {
            phoneAttempts.Add(provider.Id);
            return Task.FromException<string>(new Exception("API failed"));
        },
        (_, _) => Task.FromResult(false),
        continueAfterFailure: true);
    throw new Exception("All failed phone providers must propagate an error");
}
catch (Exception exception) when (exception.Message.Contains("First: API failed") &&
    exception.Message.Contains("Second: API failed"))
{
}
Check(phoneAttempts.SequenceEqual(new[] { "first", "second" }),
    "Phone lookup must exhaust enabled providers before reporting failure");

var joinedFlows = JsonSerializer.Deserialize<JoinFlowConfig>("{\"workflowIds\":[\"download\",\"reg-gmail\"]}",
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
Check(joinedFlows?.WorkflowIds.SequenceEqual(new[] { "download", "reg-gmail" }) == true,
    "Nối Flow must preserve the selected flow order");

var proxyFallback = new FallbackItem { Variable = "proxy", Value = "192.0.2.10:8080", Enabled = true };
var fallbackVariables = new Dictionary<string, object?>();
WorkflowFallbackHelper.Apply([proxyFallback], fallbackVariables);
Check(fallbackVariables["proxy"]?.ToString() == "192.0.2.10:8080",
    "Proxy fallback must fill an unset proxy variable");
fallbackVariables["proxy"] = "192.0.2.20:8080";
WorkflowFallbackHelper.Apply([proxyFallback], fallbackVariables);
Check(fallbackVariables["proxy"]?.ToString() == "192.0.2.20:8080",
    "Proxy fallback must not replace a proxy already fetched from a provider");
Check(WorkflowNodeExecutor.NormalizeProxyEndpoint("192.0.2.10:8080") == "192.0.2.10:8080",
    "Proxy node must accept a direct IP:port endpoint");
var proxyDuplicateConfig = new ProxyNodeConfig
{
    Action = "get_and_set", CheckDuplicate = true, DuplicateRunTypes = ["reg", "no_reg"]
};
Check(proxyDuplicateConfig.ShouldCheckDuplicate("reg") && proxyDuplicateConfig.ShouldCheckDuplicate("no_reg") &&
    !proxyDuplicateConfig.ShouldCheckDuplicate("login") && proxyDuplicateConfig.ShouldCheckDuplicate(null),
    "Proxy duplicate checks must follow selected cycle types and still work outside a cycle");
proxyDuplicateConfig.CheckDuplicate = false;
Check(!proxyDuplicateConfig.ShouldCheckDuplicate("reg"),
    "Proxy duplicate checks must stay disabled when the main checkbox is off");
Check(new ProxyNodeConfig { Action = "get_and_set", CheckDuplicate = true }.ShouldCheckDuplicate("login") &&
    !new ProxyNodeConfig { Action = "get_and_set", CheckDuplicate = true }.ShouldCheckDuplicate("no_reg"),
    "Existing proxy nodes must keep their prior REG and LOGIN defaults");
Check(WorkflowNodeExecutor.TryParseAuthenticatedProxy("192.0.2.10:8080:user:secret", out var authHost,
    out var authPort, out var authUser, out var authPassword) && authHost == "192.0.2.10" &&
    authPort == 8080 && authUser == "user" && authPassword == "secret",
    "Proxy node must parse host:port:user:password without discarding credentials");
Check(!WorkflowNodeExecutor.TryParseAuthenticatedProxy("192.0.2.10:8080", out _, out _, out _, out _),
    "Unauthenticated proxies must continue through the direct path");
Check(ProxyFormatNormalizer.Normalize("user:secret@192.0.2.10:8080", "username:password@host:port") ==
    "192.0.2.10:8080:user:secret", "Provider format must normalize user:password@host:port");
Check(ProxyFormatNormalizer.Normalize("user|secret|192.0.2.10|8080",
    "{username}|{password}|{host}|{port}") == "192.0.2.10:8080:user:secret",
    "Custom provider format must normalize alternate separators");
Check(ProxyFormatNormalizer.Normalize("192.0.2.10:8080:user:secret", "ip:port:username:password") ==
    "192.0.2.10:8080:user:secret", "Previously saved ip format must still work");
string configuredProxy = ProxyFormatNormalizer.AddConfiguredCredentials(
    "192.0.2.10:8080", "proxy-user", "p:a@ss");
Check(WorkflowNodeExecutor.TryParseAuthenticatedProxy(configuredProxy, out var configuredHost,
    out var configuredPort, out var configuredUser, out var configuredPassword) &&
    configuredHost == "192.0.2.10" && configuredPort == 8080 &&
    configuredUser == "proxy-user" && configuredPassword == "p:a@ss",
    "Configured credentials must be attached to a host:port API response");
string proxyHistoryRoot = Path.Combine(Path.GetTempPath(), "h2phone-proxy-history-" + Guid.NewGuid().ToString("N"));
var proxyHistory = new ProxyHistoryService(new AppStoragePathService(proxyHistoryRoot));
await proxyHistory.AppendAsync("192.0.2.10:8080:user:secret");
Check(!await proxyHistory.IsDuplicateAsync("192.0.2.10:9090:other:password"),
    "The current proxy fetch must not count as a duplicate");
await proxyHistory.AppendAsync("192.0.2.10:9090:other:password");
Check(await proxyHistory.IsDuplicateAsync("192.0.2.10:8080:user:secret"),
    "A second fetch of the same host must be detected even with different credentials");
Check((await proxyHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now))).Count == 2,
    "The daily JSON file must store both proxy fetches");
Check(File.Exists(proxyHistory.FilePath), "The daily JSON file must exist");
await File.WriteAllTextAsync(Path.Combine(proxyHistoryRoot, "Proxy", "proxy-history.txt"),
    "192.0.2.10:8080:user:secret\n192.0.2.10:9090:other:password\n");
var migratedHistory = new ProxyHistoryService(new AppStoragePathService(proxyHistoryRoot));
Check(await migratedHistory.IsDuplicateAsync("192.0.2.10:1234"),
    "Existing full-proxy history must remain usable after migration");
Check(File.Exists(Path.Combine(proxyHistoryRoot, "Proxy", "proxy-history.txt.migrated")),
    "Existing TXT history must be migrated");
Check(!await migratedHistory.TryAppendNewHostAsync("192.0.2.10:9999:new:credentials"),
    "A fetched proxy with an existing host must be rejected before writing");
Check((await migratedHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now))).Count == 3,
    "A rejected host must not be written to history");
Check((await migratedHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now.AddDays(-2)))).Count == 1 &&
    (await migratedHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now))).Count == 3,
    "Legacy hosts must be distributed into dated JSON files");
Check(await migratedHistory.TryAppendNewHostAsync("192.0.2.11:8080:new:credentials"),
    "A new fetched host must be accepted");
Check((await migratedHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now))).Last().Ip == "192.0.2.11",
    "An accepted proxy must write its host");
try
{
    await WorkflowVariableService.ValidateFetchedProxyAsync("192.0.2.10:9999", migratedHistory);
    throw new Exception("Duplicate proxy must fail inside the provider retry attempt");
}
catch (InvalidOperationException exception) when (exception.Message.Contains("Host proxy đã trùng"))
{
}
await WorkflowVariableService.ValidateFetchedProxyAsync("192.0.2.12:8080", migratedHistory);
Check((await migratedHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now))).Last().Ip == "192.0.2.12",
    "Accepted proxy host must be recorded during the successful attempt");
var yesterdayFile = Path.Combine(proxyHistoryRoot, "Proxy", $"proxy-history-{DateTime.Now.AddDays(-1):yyyy-MM-dd}.json");
File.Move(proxyHistory.FilePath, yesterdayFile);
var nextDayHistory = new ProxyHistoryService(new AppStoragePathService(proxyHistoryRoot));
Check(!await nextDayHistory.TryAppendNewHostAsync("192.0.2.12:9090"),
    "A proxy host from an earlier daily JSON file must remain a duplicate");
Directory.Delete(proxyHistoryRoot, recursive: true);
string fiveDayRoot = Path.Combine(Path.GetTempPath(), "h2phone-proxy-five-days-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(fiveDayRoot, "Proxy"));
await File.WriteAllLinesAsync(Path.Combine(fiveDayRoot, "Proxy", "proxy-history.txt"),
    Enumerable.Range(1, 10).Select(index => $"198.51.100.{index}:8080"));
var fiveDayHistory = new ProxyHistoryService(new AppStoragePathService(fiveDayRoot));
for (int daysAgo = 0; daysAgo < 5; daysAgo++)
    Check((await fiveDayHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now.AddDays(-daysAgo)))).Count == 2,
        "Ten legacy proxies must be split evenly across five daily files");
Check((await fiveDayHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now.AddDays(-4)))).First().Ip == "198.51.100.1" &&
    (await fiveDayHistory.GetByDateAsync(DateOnly.FromDateTime(DateTime.Now))).Last().Ip == "198.51.100.10",
    "First legacy line must be oldest and last legacy line newest");
Check(!await fiveDayHistory.TryAppendNewHostAsync("198.51.100.1:9090"),
    "Legacy proxy must remain duplicate after five-day split");
Directory.Delete(fiveDayRoot, recursive: true);
string groupedRoot = Path.Combine(Path.GetTempPath(), "h2phone-proxy-grouped-" + Guid.NewGuid().ToString("N"));
string groupedDirectory = Path.Combine(groupedRoot, "Proxy");
Directory.CreateDirectory(groupedDirectory);
string groupedBackup = Path.Combine(groupedDirectory, "proxy-history.txt.migrated");
string[] groupedHosts = Enumerable.Range(1, 10).Select(index => $"203.0.113.{index}").ToArray();
await File.WriteAllLinesAsync(groupedBackup, groupedHosts);
DateTime groupedTime = File.GetLastWriteTime(groupedBackup);
string groupedFile = Path.Combine(groupedDirectory, $"proxy-history-{groupedTime:yyyy-MM-dd}.json");
await File.WriteAllTextAsync(groupedFile, JsonSerializer.Serialize(groupedHosts.Select(host =>
    new ProxyHistoryEntry(host, "", "", "", "", "", new DateTimeOffset(groupedTime)))));
var groupedHistory = new ProxyHistoryService(new AppStoragePathService(groupedRoot));
for (int daysAgo = 0; daysAgo < 5; daysAgo++)
    Check((await groupedHistory.GetByDateAsync(DateOnly.FromDateTime(groupedTime.AddDays(-daysAgo)))).Count == 2,
        "Previously grouped JSON history must split into five daily files");
Check(!await groupedHistory.TryAppendNewHostAsync("203.0.113.1:8080"),
    "Previously grouped host must remain duplicate after splitting");
Directory.Delete(groupedRoot, recursive: true);
string correctedRoot = Path.Combine(Path.GetTempPath(), "h2phone-proxy-correct-order-" + Guid.NewGuid().ToString("N"));
string correctedDirectory = Path.Combine(correctedRoot, "Proxy");
Directory.CreateDirectory(correctedDirectory);
string correctedBackup = Path.Combine(correctedDirectory, "proxy-history.txt.migrated");
string[] correctedHosts = Enumerable.Range(1, 10).Select(index => $"192.0.2.{index}").ToArray();
await File.WriteAllLinesAsync(correctedBackup, correctedHosts);
DateOnly correctedLastDate = DateOnly.FromDateTime(File.GetLastWriteTime(correctedBackup));
for (int day = 0; day < 5; day++)
{
    DateOnly fileDate = correctedLastDate.AddDays(day - 4);
    DateTime localNoon = fileDate.ToDateTime(new TimeOnly(12, 0));
    var oldRoundRobin = new[] { day, day + 5 }.Select(index =>
        new ProxyHistoryEntry(correctedHosts[index], "", "Saved ISP", "", "", "", new DateTimeOffset(localNoon)));
    await File.WriteAllTextAsync(Path.Combine(correctedDirectory, $"proxy-history-{fileDate:yyyy-MM-dd}.json"),
        JsonSerializer.Serialize(oldRoundRobin));
}
await File.WriteAllTextAsync(Path.Combine(correctedDirectory, "proxy-history.txt.split-5-days"), "");
var correctedHistory = new ProxyHistoryService(new AppStoragePathService(correctedRoot));
Check((await correctedHistory.GetByDateAsync(correctedLastDate.AddDays(-4))).Select(entry => entry.Ip)
        .SequenceEqual(["192.0.2.1", "192.0.2.2"]) &&
    (await correctedHistory.GetByDateAsync(correctedLastDate)).Select(entry => entry.Ip)
        .SequenceEqual(["192.0.2.9", "192.0.2.10"]),
    "Already split files must be renamed to chronological dates");
Check((await correctedHistory.GetByDateAsync(correctedLastDate)).All(entry => entry.Isp == "Saved ISP"),
    "Correcting file dates must preserve existing enrichment");
Directory.Delete(correctedRoot, recursive: true);
var deviceRelays = new List<AuthenticatedProxyRelay>();
try
{
    for (int index = 0; index < 16; index++)
        deviceRelays.Add(new AuthenticatedProxyRelay("127.0.0.1", 8080, $"user{index}", "secret"));
    Check(deviceRelays.Select(relay => relay.LocalPort).Distinct().Count() == 16,
        "Each device relay must use its own local port");
}
finally
{
    foreach (var relay in deviceRelays) relay.Dispose();
}
var portProvider = new ProxyProvider
{
    ProxyBasePort = 7000,
    ApiKeys = [new ProviderApiKey { DeviceId = "device-one" },
        new ProviderApiKey { DeviceId = "device-two" }]
};
Check(portProvider.GetLocalPort(portProvider.ApiKeys[0]) == 7001 &&
    portProvider.GetLocalPort(portProvider.ApiKeys[1]) == 7002,
    "Proxy key ports must begin one above the configured base port");
var temporaryListener = new TcpListener(IPAddress.Loopback, 0);
temporaryListener.Start();
int dedicatedPort = ((IPEndPoint)temporaryListener.LocalEndpoint).Port;
temporaryListener.Stop();
using (var configuredRelay = new AuthenticatedProxyRelay(
    "127.0.0.1", 8080, "user", "secret", dedicatedPort))
    Check(configuredRelay.LocalPort == dedicatedPort,
        "A configured key port must be used without a separate assignment file");
using (var upstreamListener = new TcpListener(IPAddress.Loopback, 0))
{
    upstreamListener.Start();
    int upstreamPort = ((IPEndPoint)upstreamListener.LocalEndpoint).Port;
    using var relay = new AuthenticatedProxyRelay("127.0.0.1", upstreamPort, "user", "secret");
    using var downstream = new TcpClient();
    await downstream.ConnectAsync(IPAddress.Loopback, relay.LocalPort);
    var request = "GET http://example.com/ HTTP/1.1\r\nHost: example.com\r\nConnection: close\r\n\r\n";
    await downstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes(request));
    using var upstream = await upstreamListener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
    using var reader = new StreamReader(upstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    var received = new List<string>();
    string? line;
    while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync())) received.Add(line);
    Check(received.Contains("Proxy-Authorization: Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("user:secret"))),
        "Relay must authenticate HTTP requests to the upstream proxy");
    await upstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n"));
    using var responseReader = new StreamReader(downstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    Check(await responseReader.ReadLineAsync() == "HTTP/1.1 200 OK",
        "Relay must pass upstream responses back to the device");
}
using (var firstUpstream = new TcpListener(IPAddress.Loopback, 0))
using (var secondUpstream = new TcpListener(IPAddress.Loopback, 0))
{
    firstUpstream.Start();
    secondUpstream.Start();
    int firstPort = ((IPEndPoint)firstUpstream.LocalEndpoint).Port;
    int secondPort = ((IPEndPoint)secondUpstream.LocalEndpoint).Port;
    using var relay = new AuthenticatedProxyRelay("127.0.0.1", firstPort, "first", "secret");
    int listeningPort = relay.LocalPort;
    relay.UpdateUpstream("127.0.0.1", secondPort, "second", "new-secret");
    Check(relay.LocalPort == listeningPort,
        "Changing the upstream proxy must keep the device listener port open");
    using var downstream = new TcpClient();
    await downstream.ConnectAsync(IPAddress.Loopback, listeningPort);
    await downstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
        "GET http://example.com/ HTTP/1.1\r\nHost: example.com\r\n\r\n"));
    using var upstream = await secondUpstream.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
    using var reader = new StreamReader(upstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    var headers = new List<string>();
    string? line;
    while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync())) headers.Add(line);
    Check(headers.Contains("Proxy-Authorization: Basic " +
        Convert.ToBase64String(Encoding.UTF8.GetBytes("second:new-secret"))),
        "New connections must use the updated upstream credentials");
}
using (var upstreamListener = new TcpListener(IPAddress.Loopback, 0))
{
    upstreamListener.Start();
    int upstreamPort = ((IPEndPoint)upstreamListener.LocalEndpoint).Port;
    using var relay = new AuthenticatedProxyRelay("127.0.0.1", upstreamPort, "user", "secret");
    using var downstream = new TcpClient();
    await downstream.ConnectAsync(IPAddress.Loopback, relay.LocalPort);
    await downstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
        "CONNECT example.com:443 HTTP/1.1\r\nHost: example.com:443\r\n\r\n"));
    using var upstream = await upstreamListener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
    using var upstreamReader = new StreamReader(upstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    while (!string.IsNullOrEmpty(await upstreamReader.ReadLineAsync())) { }
    await upstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
        "HTTP/1.1 200 Connection Established\r\n\r\n"));
    using var downstreamReader = new StreamReader(downstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    await downstreamReader.ReadLineAsync();
    await downstreamReader.ReadLineAsync();
    relay.UpdateUpstream("127.0.0.1", upstreamPort, "user", "secret");
    await upstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes("still-open"));
    char[] tunnelData = new char[10];
    int tunnelRead = await downstreamReader.ReadAsync(tunnelData.AsMemory()).AsTask()
        .WaitAsync(TimeSpan.FromSeconds(3));
    Check(tunnelRead == 10 && new string(tunnelData) == "still-open",
        "Reapplying the same proxy must preserve an active device tunnel");
}
using (var upstreamListener = new TcpListener(IPAddress.Loopback, 0))
{
    upstreamListener.Start();
    int upstreamPort = ((IPEndPoint)upstreamListener.LocalEndpoint).Port;
    using var relay = new AuthenticatedProxyRelay("127.0.0.1", upstreamPort, "user", "secret");
    using var downstream = new TcpClient();
    await downstream.ConnectAsync(IPAddress.Loopback, relay.LocalPort);
    await downstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
        "CONNECT example.com:443 HTTP/1.1\r\nHost: example.com:443\r\n\r\n"));
    using var upstream = await upstreamListener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
    using var upstreamReader = new StreamReader(upstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    var headers = new List<string>();
    string? header;
    while (!string.IsNullOrEmpty(header = await upstreamReader.ReadLineAsync())) headers.Add(header);
    Check(headers.Contains("Proxy-Authorization: Basic " +
        Convert.ToBase64String(Encoding.UTF8.GetBytes("user:secret"))),
        "Relay must authenticate CONNECT requests to the upstream proxy");
    await upstream.GetStream().WriteAsync(Encoding.ASCII.GetBytes(
        "HTTP/1.1 200 Connection Established\r\n\r\n"));
    using var downstreamReader = new StreamReader(downstream.GetStream(), Encoding.ASCII, leaveOpen: true);
    Check(await downstreamReader.ReadLineAsync() == "HTTP/1.1 200 Connection Established",
        "Relay must pass CONNECT success back to the device");
    await downstreamReader.ReadLineAsync();
    relay.Dispose();
    var readBuffer = new byte[1];
    Check(await upstream.GetStream().ReadAsync(readBuffer.AsMemory()).AsTask()
        .WaitAsync(TimeSpan.FromSeconds(3)) == 0,
        "Disposing a relay must close its active upstream tunnels");
}
Check(!typeof(AuthenticatedProxyRelay).Assembly.GetReferencedAssemblies()
    .Any(assembly => assembly.Name == "Titanium.Web.Proxy"),
    "Authenticated proxy relay must not keep the Titanium dependency");
var proxyNode = new WorkflowNodeRequest
{
    Id = "proxy-test",
    Type = "proxy",
    Config = JsonSerializer.SerializeToElement(new { proxy = new { action = "set", value = "{{proxy}}" } })
};
var parsedProxy = WorkflowNodeConfigParser.Parse<ProxyNodeConfigWrapper>(proxyNode)?.Proxy;
Check(parsedProxy?.Action == "set" && parsedProxy.Value == "{{proxy}}",
    "Unified Proxy node must preserve its selected action and variable input");
var combinedProxyNode = new WorkflowNodeRequest
{
    Id = "proxy-combined-test",
    Type = "proxy",
    Config = JsonSerializer.SerializeToElement(new { proxy = new { action = "get_and_set", checkDuplicate = true } })
};
var combinedProxy = WorkflowNodeConfigParser.Parse<ProxyNodeConfigWrapper>(combinedProxyNode)?.Proxy;
Check(combinedProxy?.Action == "get_and_set" && combinedProxy.CheckDuplicate,
    "Combined Proxy node must retain its action and duplicate-host option");
try
{
    WorkflowNodeExecutor.NormalizeProxyEndpoint("http://user:password@192.0.2.10:8080");
    throw new Exception("Proxy credentials must not be silently discarded");
}
catch (Exception exception) when (exception.Message == "Proxy không đúng định dạng host:port")
{
}

var telegramHandler = new CaptureTelegramHandler();
var telegram = new TelegramNotificationService(new HttpClient(telegramHandler));
await telegram.SendNodeErrorAsync("device-test", new WorkflowNodeRequest
{
    Id = "node-test", Type = "check_apk_download", ActionText = "Kiểm tra tải APK"
}, new Exception("Test error"), new Dictionary<string, object?>
{
    ["rootWorkflowName"] = "Flow cha",
    ["workflowName"] = "Mở Link"
});
Check(telegramHandler.Message?.Contains("Flow ngoài cùng: Flow cha") == true &&
    telegramHandler.Message.Contains("Flow đang chạy: Mở Link"),
    "Nested node error notification must include both root and current workflow names");
await telegram.SendProviderSwitchAsync("device-test", "proxy", "API test", "Provider test", 2,
    new Exception("Test error"), new Dictionary<string, object?>
    {
        ["rootWorkflowName"] = "Flow cha",
        ["workflowName"] = "NO_REG"
    });
Check(telegramHandler.Message?.Contains("🔄 H2 PHONE - Đổi Provider") == true &&
    telegramHandler.Message.Contains("Flow ngoài cùng: Flow cha") &&
    telegramHandler.Message.Contains("Flow đang chạy: NO_REG"),
    "Provider switch notification must include an icon and both workflow names");

var runningWorkflows = new WorkflowCancellationService();
using var firstLoginRun = runningWorkflows.Start("device-a", "login-flow", "LOGIN_AUTO_GMAIL", "2026-11-17");
using var secondLoginRun = runningWorkflows.Start("device-b", "login-flow", "LOGIN_AUTO_GMAIL", "2026-11-18");
Check(runningWorkflows.GetRunningWorkflows().Single(item => item.DeviceId == "device-a").LoginDate == "2026-11-17" &&
    runningWorkflows.GetRunningWorkflows().Single(item => item.DeviceId == "device-b").LoginDate == "2026-11-18",
    "Running workflows must expose each device's selected Login date");
runningWorkflows.SetLoginDate("device-a", "2026-11-18");
Check(runningWorkflows.GetRunningWorkflows().Single(item => item.DeviceId == "device-a").LoginDate == "2026-11-18",
    "Running workflow Login date must update when AUTO LOGIN advances to the next day");
runningWorkflows.Complete("device-a", firstLoginRun);
runningWorkflows.Complete("device-b", secondLoginRun);

int wifiChecks = 0;
bool wifiConnected = await WorkflowNodeExecutor.WaitForWifiConnectionAsync(
    _ => Task.FromResult(++wifiChecks == 4),
    (_, _) => Task.CompletedTask,
    CancellationToken.None);
Check(wifiConnected && wifiChecks == 4,
    "Wi-Fi connection initiated must keep polling until Android confirms the requested network");

Check(BoxProtocol.Request(2).SequenceEqual(new byte[] { 0xDC, 0xAC, 0x00, 0x01, 0x01, 0x02, 0x4B, 0x24 }),
    "P30 UART connect packet must match the packet accepted by COM3");
var p30Status = new byte[76];
p30Status[54] = 0x11; // USB with board
p30Status[55] = 0x01; // USB without board
Check(BoxProtocol.ReadBoardPresence(p30Status)[0] && !BoxProtocol.ReadBoardPresence(p30Status)[1],
    "P30 status must distinguish a plugged board from a channel mode");
p30Status[52] = 2; // default OTG
p30Status[53] = 3; // high fan speed
Check(BoxProtocol.ReadDefaultMode(p30Status) == 2 && BoxProtocol.ReadFanSpeed(p30Status) == 3,
    "P30 settings must come from the ReadSys response");
var p30Telemetry = new byte[125];
p30Telemetry[4] = 0;
p30Telemetry[5] = 8;
p30Telemetry[6] = 0x11;
BitConverter.GetBytes(12.5f).CopyTo(p30Telemetry, 106);
BitConverter.GetBytes(35.2f).CopyTo(p30Telemetry, 115);
Check(BoxProtocol.TryReadTelemetry(p30Telemetry, out float temperature, out float voltage, out bool[] boards)
    && Math.Abs(temperature - 35.2f) < 0.01f && Math.Abs(voltage - 12.5f) < 0.01f && boards[0],
    "P30 telemetry must decode temperature, voltage and board presence");

string root = Path.Combine(Path.GetTempPath(), "h2phone-login-rotation-" + Guid.NewGuid());
const string sourceDate = "2020-01-16";
const string link = "link-a";
string directory = Path.Combine(root, "LinkQuota", sourceDate);
Directory.CreateDirectory(directory);
try
{
    string[] oldAccounts = Enumerable.Range(1, 10).Select(i => $"old{i}@test.com").ToArray();
    string[] freshAccounts = Enumerable.Range(1, 10).Select(i => $"new{i}@test.com").ToArray();
    var login = new Dictionary<string, object>
    {
        [link] = new
        {
            target = 10, tag = "", accountType = "gmail", preparedRuns = 1,
            accounts = oldAccounts.Select(account => new
            {
                account, password = "pass", createdAt = DateTimeOffset.Now,
                completedAt = (DateTimeOffset?)DateTimeOffset.Now
            }).ToArray()
        }
    };
    await File.WriteAllTextAsync(Path.Combine(directory, "login.json"), JsonSerializer.Serialize(login));
    var source = new Dictionary<string, object>
    {
        [link] = new
        {
            target = 20,
            savedData = oldAccounts.Concat(freshAccounts).Select(account => new
            {
                account, password = "source-pass", createdAt = DateTimeOffset.Now
            }).ToArray()
        }
    };
    await File.WriteAllTextAsync(Path.Combine(directory, "auto.json"), JsonSerializer.Serialize(source));
    var service = new LinkQuotaService(new AppStoragePathService(root));
    var config = new CodeSetConfig { Codes = [new CodeSetItem { Value = link, Quota = 10 }] };
    var first = await service.PrepareLoginStatisticsAsync(sourceDate, config);
    var selected = first.Links.Single().SavedData;
    Check(selected.Count == 10, "Expected ten accounts after rotation");
    Check(selected.Count(item => item.Password == "pass") == 5, "Expected five accounts retained from AUTO LOGIN");
    Check(selected.Count(item => item.Password == "source-pass") == 5, "Expected five accounts drawn from statistics");
    Check(selected.All(item => item.LoginStatus == "pending"), "Expected rotated accounts to be pending");
    await service.FinishLoginAsync(sourceDate, link, selected[0].Account, true);
    var restartedService = new LinkQuotaService(new AppStoragePathService(root));
    var second = await restartedService.PrepareLoginStatisticsAsync(sourceDate, config);
    Check(second.Links.Single().SavedData.Select(item => item.Account).ToHashSet().SetEquals(
        selected.Select(item => item.Account)), "Expected no second rotation on the same day");
    Check(second.Links.Single().SavedData.Count(item => item.LoginStatus == "completed") == 1,
        "Expected completed status to survive a second run");
    await restartedService.FinishLoginAsync(sourceDate, link, selected[1].Account, false);
    var afterFailure = await restartedService.GetLoginStatisticsAsync(sourceDate);
    Check(afterFailure.Links.Single().SavedData.Count == 10 &&
        afterFailure.Links.Single().SavedData.All(item => item.Account != selected[1].Account),
        "A failed login must be skipped and replaced by another available account");
    var afterRestart = await new LinkQuotaService(new AppStoragePathService(root))
        .PrepareLoginStatisticsAsync(sourceDate, config);
    Check(afterRestart.Links.Single().SavedData.All(item => item.Account != selected[1].Account),
        "A failed account must not be selected again in the same date");
    string canceledAccount = afterRestart.Links.Single().SavedData
        .First(item => item.LoginStatus == "pending").Account;
    await restartedService.FinishLoginAsync(sourceDate, link, canceledAccount, false, canceled: true);
    Check((await restartedService.GetLoginStatisticsAsync(sourceDate)).Links.Single().SavedData
        .Any(item => item.Account == canceledAccount),
        "Stopping a workflow must not blacklist the current account");
    const string emptyLoginDate = "2020-01-17";
    string emptyLoginDirectory = Path.Combine(root, "LinkQuota", emptyLoginDate);
    Directory.CreateDirectory(emptyLoginDirectory);
    await File.WriteAllTextAsync(Path.Combine(emptyLoginDirectory, "auto.json"), JsonSerializer.Serialize(source));
    var initial = await service.PrepareLoginStatisticsAsync(emptyLoginDate, config);
    Check(initial.Links.Single().SavedData.Count == 10, "Expected normal initial selection without AUTO LOGIN data");
    Check(initial.Links.Single().SavedData.All(item => item.LoginStatus == "pending"),
        "Expected initial accounts to be pending");
    Console.WriteLine("PASS: next-day rotation keeps half and selects half, then stays stable");
}
finally
{
    Directory.Delete(root, recursive: true);
}

var otpStatuses = new List<string>();
await WorkflowVariableService.WaitWithCountdownAsync(1, "Lấy OTP Gmail", 1, 2,
    (status, _) => { otpStatuses.Add(status); return Task.CompletedTask; }, CancellationToken.None);
Check(otpStatuses.SequenceEqual(["Lấy OTP Gmail - chờ 1s (1/2)"]),
    "OTP retry should report the countdown");
Check(WorkflowVariableService.FormatRetryStatus("Lấy OTP Gmail", 1, 2) == "Lấy OTP Gmail (1/2)" &&
    WorkflowVariableService.FormatRetryStatus("Lấy OTP Gmail", 2, 2) == "Lấy OTP Gmail (2/2)",
    "OTP retry should show the current attempt and configured total");
Console.WriteLine("PASS: OTP retry reports remaining wait time");

string corruptRoot = Path.Combine(Path.GetTempPath(), "h2phone-corrupt-quota-" + Guid.NewGuid());
string corruptDate = DateTime.Now.ToString("yyyy-MM-dd");
string corruptDirectory = Path.Combine(corruptRoot, "LinkQuota", corruptDate);
Directory.CreateDirectory(corruptDirectory);
try
{
    string autoPath = Path.Combine(corruptDirectory, "auto.json");
    string noRegPath = Path.Combine(corruptDirectory, "no_reg.json");
    await File.WriteAllBytesAsync(autoPath, [0, 0, 0]);
    await File.WriteAllBytesAsync(noRegPath, [0, 0, 0]);
    var service = new LinkQuotaService(new AppStoragePathService(corruptRoot));
    var codeSet = new CodeSetConfig { Codes = [new CodeSetItem { Value = "link-a", Quota = 2 }] };
    await service.SyncNewConfiguredCodesAsync([codeSet]);
    Check(File.Exists(autoPath) && File.Exists(noRegPath), "Quota files should be recreated");
    Check(Directory.GetFiles(corruptDirectory, "auto.json.corrupt-*").Length == 1,
        "Corrupt AUTO quota should be preserved");
    Check(Directory.GetFiles(corruptDirectory, "no_reg.json.corrupt-*").Length == 1,
        "Corrupt NO REG quota should be preserved");
    Check((await File.ReadAllBytesAsync(Directory.GetFiles(corruptDirectory, "auto.json.corrupt-*")[0]))
        .SequenceEqual(new byte[] { 0, 0, 0 }), "Corrupt quota backup should preserve original bytes");
    Console.WriteLine("PASS: corrupt quota files are preserved and recreated");
}
finally
{
    Directory.Delete(corruptRoot, recursive: true);
}

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

sealed class CaptureTelegramHandler : HttpMessageHandler
{
    public string? Message { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
        Message = body.RootElement.GetProperty("text").GetString();
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
    }
}
