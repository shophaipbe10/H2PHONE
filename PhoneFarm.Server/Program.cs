using PhoneFarm.Core.Services.WorkFlow;
using PhoneFarm.Server.Hubs;
using PhoneFarm.Server.Services.Config;
using PhoneFarm.Server.Services.Devices;
using PhoneFarm.Server.Services.WorkFlow;
using CoreConfigService = PhoneFarm.Core.Services.Config.ConfigService;
using CoreConfigSqliteService = PhoneFarm.Core.Services.Config.ConfigSqliteService;
using CoreDeviceChangeService = PhoneFarm.Core.Services.Devices.DeviceChangeService;
using CoreDeviceConfigService = PhoneFarm.Core.Services.Devices.DeviceConfigService;
using CoreDeviceListService = PhoneFarm.Core.Services.Devices.DeviceListService;
using CoreDevicePropertyService = PhoneFarm.Core.Services.Devices.DevicePropertyService;
using CoreDeviceRandomService = PhoneFarm.Core.Services.Devices.DeviceRandomService;
using CoreWorkflowEngineService = PhoneFarm.Core.Services.WorkFlow.WorkflowService;
using CoreWorkflowFileStoreService = PhoneFarm.Core.Services.WorkFlow.WorkflowSqliteService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

builder.Services.AddSignalR();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


builder.Services.AddSingleton<CoreDevicePropertyService>();
builder.Services.AddSingleton<CoreDeviceConfigService>();
builder.Services.AddSingleton<CoreDeviceRandomService>();
builder.Services.AddSingleton<CoreDeviceChangeService>();
builder.Services.AddSingleton<CoreDeviceListService>();
builder.Services.AddSingleton<DeviceRealtimeService>();
builder.Services.AddSingleton<DeviceManagerService>();
builder.Services.AddHostedService<DeviceStatusMonitorService>();


builder.Services.AddSingleton<CoreWorkflowEngineService>();
builder.Services.AddSingleton<CoreWorkflowFileStoreService>();
builder.Services.AddSingleton<WorkFlowManagerService>();

builder.Services.AddSingleton<CoreConfigSqliteService>();
builder.Services.AddSingleton<CoreConfigService>();
builder.Services.AddSingleton<ConfigManagerService>();



builder.Services.AddSingleton<WorkflowSqliteService>();
builder.Services.AddSingleton<WorkflowVariableService>();
builder.Services.AddSingleton<WorkflowNodeExecutor>();
builder.Services.AddSingleton<WorkflowService>();
builder.Services.AddSingleton<WorkFlowManagerService>();




builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.MapHub<DeviceHub>("/hubs/devices");

app.Run();