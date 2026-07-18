
using PhoneFarm.Core.Requests.WorkFlow;

namespace PhoneFarm.Core.Models.WorkFlow
{
    public class WorkflowFileItem
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public List<WorkflowNodeRequest> Nodes { get; set; } = new();

        public List<WorkflowEdgeRequest> Edges { get; set; } = new();

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}