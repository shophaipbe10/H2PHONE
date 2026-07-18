namespace PhoneFarm.Core.Services.WorkFlow.Helpers
{
    public static class WorkflowVariableHelper
    {
        public static string ReplaceVariables(
            string? text,
            IReadOnlyDictionary<string, object?> variables
        )
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string result = text;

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
                string text = value?.ToString()?.Trim() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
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
