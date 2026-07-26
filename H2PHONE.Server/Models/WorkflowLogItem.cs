namespace H2PHONE.Server.Models
{
    public sealed class WorkflowLogItem
    {
        public string Id { get; init; } = Guid.NewGuid().ToString("N");
        public string RunId { get; init; } = string.Empty;
        public string? WorkflowId { get; init; }
        public string? WorkflowName { get; init; }
        public string DeviceId { get; init; } = string.Empty;
        public string? NodeId { get; init; }
        public string? NodeType { get; init; }
        public string ActionText { get; init; } = string.Empty;
        public string Status { get; init; } = "running";
        public string Message { get; init; } = string.Empty;
        public string? ErrorMessage { get; init; }
        public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    }
}
