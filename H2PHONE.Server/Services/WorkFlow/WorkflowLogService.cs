using System.Collections.Concurrent;
using System.Text.Json;
using H2PHONE.Core.Services.Files;
using H2PHONE.Server.Hubs;
using H2PHONE.Server.Models;
using Microsoft.AspNetCore.SignalR;

namespace H2PHONE.Server.Services.WorkFlow
{
    public sealed class WorkflowLogService
    {
        private const int MaxLogCount = 1000;
        private readonly ConcurrentQueue<WorkflowLogItem> _logs = new();
        private readonly IHubContext<DeviceHub> _hubContext;
        private readonly ILogger<WorkflowLogService> _logger;
        private readonly SemaphoreSlim _fileLock = new(1, 1);

        public WorkflowLogService(IHubContext<DeviceHub> hubContext, ILogger<WorkflowLogService> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public IReadOnlyList<WorkflowLogItem> GetRecent()
        {
            return _logs.Reverse().ToList();
        }

        public async Task AddAsync(WorkflowLogItem item, bool persistCycleError = false)
        {
            _logs.Enqueue(item);

            while (_logs.Count > MaxLogCount)
                _logs.TryDequeue(out _);

            if (persistCycleError && item.Status == "failed")
                await SaveCycleErrorAsync(item);

            await _hubContext.Clients.All.SendAsync("OnWorkflowLog", item);
        }

        private async Task SaveCycleErrorAsync(WorkflowLogItem item)
        {
            await _fileLock.WaitAsync();
            try
            {
                string directory = AppStoragePathService.Default.GetDirectoryPath("Logs");
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory,
                    $"workflow-cycle-errors-{item.CreatedAt.ToLocalTime():yyyy-MM-dd}.jsonl");
                await File.AppendAllTextAsync(path, JsonSerializer.Serialize(item) + Environment.NewLine);
            }
            catch (Exception error)
            {
                _logger.LogError(error, "Could not save workflow cycle error for device {DeviceId}", item.DeviceId);
            }
            finally { _fileLock.Release(); }
        }

        public void Clear()
        {
            while (_logs.TryDequeue(out _)) { }
        }
    }
}
