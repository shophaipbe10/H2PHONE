namespace H2.Server.Android.Services.Workflow.Helpers
{
    public static class WorkflowVariableHelper
    {
        public static string ReplaceVariables(
            string? template,
            IReadOnlyDictionary<string, object?> variables
        )
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            string result = template;

            foreach (KeyValuePair<string, object?> item in variables)
            {
                result = result.Replace(
                    $"{{{{{item.Key}}}}}",
                    item.Value?.ToString() ?? string.Empty,
                    StringComparison.OrdinalIgnoreCase
                );
            }

            return result;
        }

        public static string GetText(
            IReadOnlyDictionary<string, object?> variables,
            string key,
            bool required = false
        )
        {
            if (
                variables.TryGetValue(
                    key,
                    out object? value
                )
            )
            {
                string variableValue = value?.ToString()?.Trim() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(variableValue))
                {
                    return variableValue;
                }
            }

            if (required)
            {
                throw new Exception(
                    $"Không tìm thấy biến hoặc biến đang trống: {key}"
                );
            }

            return string.Empty;
        }
    }
}
