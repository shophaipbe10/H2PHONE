using H2PHONE.Core.Services.Box;
using H2PHONE.Server.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace H2PHONE.Server.Services.Box;

public sealed class BoxRealtimeService(BoxControlService box, IHubContext<DeviceHub> hub) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        BoxStatus? previous = null;
        BoxLog[] previousLogs = [];
        while (!stoppingToken.IsCancellationRequested)
        {
            box.ReadNotifications();
            BoxStatus status = box.GetStatus();
            BoxLog[] logs = box.GetLogs().ToArray();
            if (previous == null || !SameStatus(previous, status))
                await hub.Clients.All.SendAsync("OnBoxStatus", status, stoppingToken);
            if (!previousLogs.SequenceEqual(logs))
                await hub.Clients.All.SendAsync("OnBoxLogs", logs, stoppingToken);
            previous = status;
            previousLogs = logs;
            await Task.Delay(status.Connected ? 150 : 500, stoppingToken);
        }
    }

    private static bool SameStatus(BoxStatus a, BoxStatus b) =>
        a.Connected == b.Connected && a.PortName == b.PortName &&
        a.Temperature == b.Temperature && a.Voltage == b.Voltage &&
        a.FanSpeed == b.FanSpeed && a.DefaultMode == b.DefaultMode &&
        a.Channels.SequenceEqual(b.Channels) && a.BoardPresent.SequenceEqual(b.BoardPresent) &&
        a.AdbOrdinals.SequenceEqual(b.AdbOrdinals);
}
