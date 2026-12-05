namespace H2.Android.Core.Requests.WorkFlow
{
    public class SaveWorkflowRequest
    {
        public string? Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? FolderId { get; set; }

        public List<WorkflowNodeRequest> Nodes { get; set; } = new();

        public List<WorkflowEdgeRequest> Edges { get; set; } = new();
    }
}
