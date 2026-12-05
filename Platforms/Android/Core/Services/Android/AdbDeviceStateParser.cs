namespace H2.Android.Core.Services.Android;

internal static class AdbDeviceStateParser
{
    internal static bool IsUnauthorized(string deviceLine)
    {
        string[] columns = deviceLine.Split(
            [' ', '\t'],
            StringSplitOptions.RemoveEmptyEntries
        );

        return columns.Length >= 2 &&
            string.Equals(columns[1], "unauthorized", StringComparison.OrdinalIgnoreCase);
    }
}

