namespace H2.Server.Android.Requests.Workflow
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
