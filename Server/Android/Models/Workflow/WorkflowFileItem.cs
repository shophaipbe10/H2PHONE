
using H2.Server.Android.Requests.Workflow;

namespace H2.Server.Android.Models.Workflow
{
    public class WorkflowFileItem
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string FolderId { get; set; } = string.Empty;

        public int SortOrder { get; set; }

        public List<WorkflowNodeRequest> Nodes { get; set; } = new();

        public List<WorkflowEdgeRequest> Edges { get; set; } = new();

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
