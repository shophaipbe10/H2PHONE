namespace H2.Android.Core.Requests.WorkFlow
{
    public sealed class WorkflowFolderNameRequest
    {
        public string Name { get; set; } = string.Empty;
    }

    public sealed class MoveWorkflowFolderRequest
    {
        public string FolderId { get; set; } = string.Empty;
    }

    public sealed class ReorderWorkflowFoldersRequest
    {
        public List<string> FolderIds { get; set; } = new();
    }

    public sealed class ReorderWorkflowsRequest
    {
        public string FolderId { get; set; } = string.Empty;
        public List<string> WorkflowIds { get; set; } = new();
    }
}
