using System.Text.Json;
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
var proxyNode = new WorkflowNodeRequest
{
    Id = "proxy-test",
    Type = "proxy",
    Config = JsonSerializer.SerializeToElement(new { proxy = new { action = "set", value = "{{proxy}}" } })
};
var parsedProxy = WorkflowNodeConfigParser.Parse<ProxyNodeConfigWrapper>(proxyNode)?.Proxy;
Check(parsedProxy?.Action == "set" && parsedProxy.Value == "{{proxy}}",
    "Unified Proxy node must preserve its selected action and variable input");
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
