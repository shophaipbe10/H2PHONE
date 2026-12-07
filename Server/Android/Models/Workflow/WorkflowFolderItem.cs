namespace H2.Server.Android.Models.Workflow
{
    public sealed class WorkflowFolderItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }
}
