using H2PHONE.Core.Models.ProviderConfig;

namespace H2PHONE.Core.Services.WorkFlow.Helpers
{
    public static class WorkflowFallbackHelper
    {
        public static void Apply(IEnumerable<FallbackItem> fallbacks, Dictionary<string, object?> variables)
        {
            if (string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, "code")) &&
                !string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, "linkCode")))
                variables["code"] = variables["linkCode"];

            foreach (FallbackItem item in fallbacks)
            {
                if (!item.Enabled || string.IsNullOrWhiteSpace(item.Value) ||
                    item.Variable is not ("code" or "account" or "password"))
                    continue;

                if (string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, item.Variable)))
                    variables[item.Variable] = item.Value;
            }

            if (string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, "linkCode")) &&
                !string.IsNullOrWhiteSpace(WorkflowVariableHelper.GetText(variables, "code")))
                variables["linkCode"] = variables["code"];
        }
    }
}
