using H2.Android.Core.Database;
using H2.Android.Core.Models.RandomInfo;
using H2.Android.Core.Services.Notifications;
using H2.Android.Core.Services.WorkFlow;
using H2.Server.Hubs;
using H2.Android.Core.Services.ProviderConfig;
using H2.Server.Services.Devices;
using H2.Server.Services.Ios;
using H2.iOS.Core;
using H2.Server.Services.WorkFlow;
using H2.Android.Core.Services.Network;
using H2.Android.Core.Services.Box;
using H2.Android.Core.Services.Proxy;
using H2.Android.Core.Services.Android;

using CoreProviderConfigService = H2.Android.Core.Services.ProviderConfig.ProviderConfigService;
using CoreProviderConfigSqliteService = H2.Android.Core.Services.ProviderConfig.ProviderConfigSqliteService;
using CoreDeviceChangeService = H2.Android.Core.Services.Devices.DeviceChangeService;
using CoreDeviceCommandService = H2.Android.Core.Services.Devices.DeviceCommandService;
using CoreDeviceConfigService = H2.Android.Core.Services.Devices.DeviceConfigService;
using CoreDeviceListService = H2.Android.Core.Services.Devices.DeviceListService;
using CoreLocalDeviceService = H2.Android.Core.Services.Devices.LocalDeviceService;
using CoreDevicePropertyService = H2.Android.Core.Services.Devices.DevicePropertyService;
using CoreDeviceRandomService = H2.Android.Core.Services.Devices.DeviceRandomService;
using CoreDeviceSqliteService = H2.Android.Core.Services.Devices.DeviceSqliteService;
using CoreWorkflowEngineService = H2.Android.Core.Services.WorkFlow.WorkflowService;
using CoreWorkflowSqliteService = H2.Android.Core.Services.WorkFlow.WorkflowSqliteService;
using CoreAppStoragePathService = H2.Android.Core.Services.Files.AppStoragePathService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


// ================================
// DEVICE
// ================================

builder.Services.AddSingleton<CoreAppStoragePathService>();
builder.Services.AddSingleton<CoreDeviceSqliteService>();
builder.Services.AddSingleton<PhoneDataOffline>();
builder.Services.AddSingleton<CoreDevicePropertyService>();
builder.Services.AddSingleton<CoreDeviceConfigService>();
builder.Services.AddSingleton<CoreLocalDeviceService>();
builder.Services.AddSingleton<CoreDeviceRandomService>();
builder.Services.AddSingleton<CoreDeviceChangeService>();
builder.Services.AddSingleton<CoreDeviceListService>();
builder.Services.AddSingleton<DeviceRealtimeService>();
builder.Services.AddSingleton<DeviceManagerService>();
builder.Services.AddSingleton<CoreDeviceCommandService>();
builder.Services.AddSingleton<BoxControlService>();
builder.Services.AddHostedService<H2.Server.Services.Box.BoxRealtimeService>();
builder.Services.AddSingleton<DeviceMirrorService>();
builder.Services.AddSingleton<IosDeviceMirrorService>();
builder.Services.AddHostedService<DeviceStatusMonitorService>();
builder.Services.AddSingleton<IosAgentClient>();
builder.Services.AddSingleton<IosUsbMuxService>();
builder.Services.AddSingleton<IosControlService>();


// ================================
// CONFIG PROVIDER
// ================================

builder.Services.AddSingleton<CoreProviderConfigSqliteService>();
builder.Services.AddSingleton<CoreProviderConfigService>();
builder.Services.AddSingleton<H2.Android.Core.Services.ProviderConfig.ProviderBalanceService>();


// ================================
// PROXY THEO THIẾT BỊ
// ================================



// ProviderConfigManagerService cần CoreProviderConfigService
// và CoreProxyService để xóa cấu hình thiết bị
// khi Proxy Provider bị xóa.
builder.Services.AddSingleton<ProviderConfigManagerService>();


// ================================
// WORKFLOW
// ================================

builder.Services.AddSingleton<Ac1000FModemRebootService>();
builder.Services.AddSingleton<IModemRebootService>(services =>
    services.GetRequiredService<Ac1000FModemRebootService>()
);
builder.Services.AddSingleton<ModemAutoRebootSettingsService>();
builder.Services.AddSingleton<IModemAutoRebootSettings>(services =>
    services.GetRequiredService<ModemAutoRebootSettingsService>()
);
builder.Services.AddSingleton<WifiInternetWatchdog>();
builder.Services.AddSingleton<RegPhoneSettingsService>();
builder.Services.AddSingleton<NamedCycleRunNowService>();
builder.Services.AddSingleton<IRegPhoneSettings>(services =>
    services.GetRequiredService<RegPhoneSettingsService>()
);

// WorkflowVariableService cần:
// - CoreProviderConfigService
builder.Services.AddSingleton<WorkflowVariableService>();
builder.Services.AddSingleton<LinkQuotaService>();
builder.Services.AddSingleton<WorkflowCancellationService>();
builder.Services.AddSingleton<IAdbServerController, AdbServerController>();
builder.Services.AddSingleton<AdbRestartCoordinator>();
builder.Services.AddSingleton<UnauthorizedAdbRecoveryPolicy>();
builder.Services.AddSingleton(new TelegramNotificationService(
    new HttpClient { Timeout = TimeSpan.FromSeconds(10) }
));
builder.Services.AddSingleton<WorkflowNodeExecutor>();
builder.Services.AddSingleton<CoreWorkflowSqliteService>();
builder.Services.AddSingleton<CoreWorkflowEngineService>();
builder.Services.AddSingleton<WorkflowLogService>();
builder.Services.AddSingleton<WorkFlowManagerService>();


// ================================
// CORS
// ================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173",
                "http://127.0.0.1:5173",
                "https://127.0.0.1:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();


// Khởi tạo H2PHONEDB.db và các bảng:
// - workflow
// - config
// - proxy_device_configs
H2PhoneDBInitializer.Initialize();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.UseAuthorization();
app.UseWebSockets();

app.MapControllers();
app.MapHub<DeviceHub>("/hubs/devices");

// Android screen mirror WebSocket
app.Map("/ws/devices/{deviceId}/mirror", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
    string serial = context.Request.RouteValues["deviceId"]?.ToString() ?? "";
    DeviceManagerService manager = context.RequestServices.GetRequiredService<DeviceManagerService>();
    if (manager.GetDevice(serial) == null) { context.Response.StatusCode = 404; return; }
    int maxSize = int.TryParse(context.Request.Query["maxSize"], out int requestedSize) ? Math.Clamp(requestedSize, 480, 1600) : 1600;
    int maxFps = int.TryParse(context.Request.Query["maxFps"], out int requestedFps) ? Math.Clamp(requestedFps, 5, 60) : 60;
    using System.Net.WebSockets.WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
    await context.RequestServices.GetRequiredService<DeviceMirrorService>().StreamAsync(serial, socket, maxSize, maxFps, context.RequestAborted);
});

// iOS screen mirror WebSocket
app.Map("/ws/ios/{connectionId}/mirror", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
    string connectionId = context.Request.RouteValues["connectionId"]?.ToString() ?? "";
    IosControlService iosService = context.RequestServices.GetRequiredService<IosControlService>();
    var connection = iosService.ListConnections().FirstOrDefault(c => c.Id == connectionId);
    if (connection == null) { context.Response.StatusCode = 404; return; }
    int fps = int.TryParse(context.Request.Query["fps"], out int requestedFps) ? Math.Clamp(requestedFps, 10, 30) : 30;
    using System.Net.WebSockets.WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
    await context.RequestServices.GetRequiredService<IosDeviceMirrorService>().StreamAsync(connectionId, socket, fps, context.RequestAborted);
});

app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "ok",
        application = "H2.Server"
    });
});

app.MapPost("/internal/shutdown", (HttpContext context, IHostApplicationLifetime lifetime) =>
{
    if (context.Connection.RemoteIpAddress is not { } remoteAddress ||
        !System.Net.IPAddress.IsLoopback(remoteAddress))
        return Results.StatusCode(403);
    _ = Task.Run(async () =>
    {
        await Task.Delay(100);
        lifetime.StopApplication();
    });
    return Results.Ok();
});

try
{
    app.Run();
}
finally
{
    AuthenticatedProxyRelay.CloseAllAsync().GetAwaiter().GetResult();
}
