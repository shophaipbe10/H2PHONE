namespace H2.Server.Android.Services.Box;

public static class BoxAdbOrderMapper
{
    public static bool IsModeChangeAccepted(int result) => result is >= 0 and <= 3;

    public static int? FindMissingOrdinal(IReadOnlyList<string> baseline, IReadOnlyCollection<string> current)
    {
        string? missingDevice = FindSingleMissingDevice(baseline, current);
        if (missingDevice == null) return null;

        int index = baseline.ToList().FindIndex(deviceId =>
            string.Equals(deviceId, missingDevice, StringComparison.OrdinalIgnoreCase)
        );
        return index >= 0 ? index + 1 : null;
    }

    public static string? FindSingleMissingDevice(IReadOnlyCollection<string> before, IReadOnlyCollection<string> current)
    {
        HashSet<string> currentIds = current.ToHashSet(StringComparer.OrdinalIgnoreCase);
        string[] missing = before.Where(deviceId => !currentIds.Contains(deviceId)).ToArray();
        return missing.Length == 1 ? missing[0] : null;
    }
}
