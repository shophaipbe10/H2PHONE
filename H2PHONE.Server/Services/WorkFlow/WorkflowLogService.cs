using System.Collections.Concurrent;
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

        public WorkflowLogService(IHubContext<DeviceHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public IReadOnlyList<WorkflowLogItem> GetRecent()
        {
            return _logs.Reverse().ToList();
        }

        public async Task AddAsync(WorkflowLogItem item)
        {
            _logs.Enqueue(item);

            while (_logs.Count > MaxLogCount)
                _logs.TryDequeue(out _);

            await _hubContext.Clients.All.SendAsync("OnWorkflowLog", item);
        }

        public void Clear()
        {
            while (_logs.TryDequeue(out _)) { }
        }
    }
}
