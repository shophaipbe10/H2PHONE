using System.Text.Json;

namespace H2PHONE.Core.Requests.WorkFlow
{
    public class RunWorkflowRequest
    {
        public List<string> DeviceIds { get; set; } = new();

        public string? WorkflowId { get; set; }

        public List<WorkflowNodeRequest> Nodes { get; set; } = new();

        public List<WorkflowEdgeRequest> Edges { get; set; } = new();

        public string RunMode { get; set; } = "sequential";
        public string? LoginDate { get; set; }
        public int LoginPercent { get; set; } = 50;
    }

    public class WorkflowNodeRequest
    {
        public string Id { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;

        public string ActionText { get; set; } = string.Empty;

        public WorkflowNodePositionRequest? Position { get; set; }

        public JsonElement? Config { get; set; }
    }

    public class WorkflowNodePositionRequest
    {
        public double X { get; set; }

        public double Y { get; set; }
    }

    public class WorkflowEdgeRequest
    {
        public string Id { get; set; } = string.Empty;

        public string Source { get; set; } = string.Empty;

        public string? SourceHandle { get; set; }

        public string Target { get; set; } = string.Empty;
    }
}
