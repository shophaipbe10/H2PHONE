using System.Text.Json;

namespace H2.Server.Android.Services.Workflow.Helpers
{
    public static class WorkflowJsonHelper
    {
        public static object? ExtractValue(
            string responseText,
            string? responsePath
        )
        {
            if (string.IsNullOrWhiteSpace(responseText))
            {
                return string.Empty;
            }

            if (string.IsNullOrWhiteSpace(responsePath))
            {
                return responseText;
            }

            try
            {
                using JsonDocument document =
                    JsonDocument.Parse(responseText);

                JsonElement current = document.RootElement;

                string[] parts = responsePath.Split(
                    '.',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries
                );

                foreach (string part in parts)
                {
                    if (current.ValueKind == JsonValueKind.Object)
                    {
                        if (!TryGetPropertyIgnoreCase(current, part, out JsonElement child))
                        {
                            return null;
                        }

                        current = child;
                        continue;
                    }

                    if (
                        current.ValueKind == JsonValueKind.Array &&
                        int.TryParse(part, out int index)
                    )
                    {
                        if (
                            index < 0 ||
                            index >= current.GetArrayLength()
                        )
                        {
                            return null;
                        }

                        current = current[index];
                        continue;
                    }

                    return null;
                }

                return ToObject(current);
            }
            catch (JsonException)
            {
                return responseText;
            }
        }

        private static bool TryGetPropertyIgnoreCase(
            JsonElement element,
            string propertyName,
            out JsonElement value
        )
        {
            if (element.TryGetProperty(propertyName, out value))
            {
                return true;
            }

            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (
                    property.Name.Equals(
                        propertyName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static object? ToObject(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),

                JsonValueKind.Number =>
                    element.TryGetInt64(out long longValue)
                        ? longValue
                        : element.GetDouble(),

                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,

                _ => element.GetRawText()
            };
        }
    }
}
