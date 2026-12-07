using H2.Server.Android.Models.ProviderConfig;

namespace H2.Server.Android.Services.Workflow.Helpers
{
    public static class WorkflowFallbackHelper
    {
        public static void Apply(IEnumerable<FallbackItem> fallbacks, Dictionary<string, object?> variables)
        {
            foreach (FallbackItem item in fallbacks)
            {
                if (!item.Enabled || string.IsNullOrWhiteSpace(item.Value) ||
                    item.Variable is not ("code" or "account" or "password" or "proxy"))
                    continue;

                if (string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, item.Variable)))
                    variables[item.Variable] = item.Value;
            }

        }
    }
}
