using H2.Server.Android.Requests.Workflow;
using System.Text.Json;

namespace H2.Server.Android.Services.Workflow.Helpers
{
    public static class WorkflowNodeConfigParser
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static T? Parse<T>(WorkflowNodeRequest node)
        {
            if (node.Config == null)
            {
                return default;
            }

            string json = node.Config.Value.GetRawText();

            if (string.IsNullOrWhiteSpace(json))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(
                json,
                JsonOptions
            );
        }
    }
}
