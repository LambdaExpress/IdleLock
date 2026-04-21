namespace IdleLock.Core.Settings;

public static class PackageListParser
{
    private static readonly char[] Separators = [',', ';', '\n', '\r', '\t', ' '];

    public static IReadOnlyList<string> Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        return value
            .Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string Serialize(IEnumerable<string> packageNames)
    {
        return string.Join(", ", packageNames.Select(NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase));
    }

    public static string NormalizePackageName(string? packageName)
    {
        return packageName?.Trim().ToLowerInvariant() ?? string.Empty;
    }
}
