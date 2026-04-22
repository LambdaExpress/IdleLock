using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

public sealed class ConfigUiStateFactory
{
    private readonly ITextProvider _text;

    public ConfigUiStateFactory(ITextProvider text)
    {
        _text = text;
    }

    public ConfigUiState Create(IdleLockSettings settings)
    {
        return new ConfigUiState(
            settings.PermissionDisclosureAccepted,
            settings.PermissionDisclosureAccepted
                ? _text.Get(AppText.SetupDisclosureAccepted)
                : _text.Get(AppText.SetupDisclosureBody),
            DisclosureActionVisible: !settings.PermissionDisclosureAccepted,
            settings.IdleLockEnabled,
            settings.TimeoutMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture),
            settings.MediaPauseEnabled,
            NormalizePackageNames(settings.MediaAppBlockList));
    }

    public static bool TryReadTimeout(
        string timeoutText,
        out int timeoutMinutes,
        out ConfigUiEffect error)
    {
        if (!int.TryParse(timeoutText, out timeoutMinutes))
        {
            error = ConfigUiEffect.TimeoutNotNumber;
            return false;
        }

        var validation = IdleLockSettings.ValidateTimeoutMinutes(timeoutMinutes);
        if (!validation.IsValid)
        {
            error = ConfigUiEffect.TimeoutOutOfRange;
            return false;
        }

        error = ConfigUiEffect.None;
        return true;
    }

    public static IReadOnlyList<string> NormalizePackageNames(IEnumerable<string> packageNames)
    {
        return packageNames
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
