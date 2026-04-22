using System.Globalization;
using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

internal sealed class ConfigViewModel
{
    private readonly IIdleLockSettingsStore _settingsStore;
    private readonly IPermissionStatusProvider _permissionStatusProvider;
    private readonly Func<int, string> _getString;

    public ConfigViewModel(
        IIdleLockSettingsStore settingsStore,
        IPermissionStatusProvider permissionStatusProvider,
        Func<int, string> getString)
    {
        _settingsStore = settingsStore;
        _permissionStatusProvider = permissionStatusProvider;
        _getString = getString;
        State = CreateState(_settingsStore.Load());
    }

    public ConfigUiState State { get; private set; }

    public ConfigUiState Refresh()
    {
        State = CreateState(_settingsStore.Load());
        return State;
    }

    public ConfigActionResult AcceptPermissionDisclosure()
    {
        var settings = _settingsStore.Load() with { PermissionDisclosureAccepted = true };
        _settingsStore.Save(settings);
        State = CreateState(settings);
        return ConfigActionResult.WithEffect(State, ConfigUiEffect.PermissionDisclosureAccepted, saved: true);
    }

    public ConfigActionResult ToggleIdleLock(string? timeoutText)
    {
        if (!State.IdleLockEnabled)
        {
            if (!_permissionStatusProvider.AccessibilityEnabled)
            {
                return ConfigActionResult.WithEffect(State, ConfigUiEffect.AccessibilityRequired);
            }

            if (!State.PermissionDisclosureAccepted)
            {
                return ConfigActionResult.WithEffect(State, ConfigUiEffect.DisclosureRequired);
            }
        }

        var previousState = State;
        State = State with
        {
            IdleLockEnabled = !State.IdleLockEnabled,
            TimeoutText = timeoutText ?? State.TimeoutText
        };

        return SaveState(rollbackState: previousState);
    }

    public ConfigActionResult ToggleMediaPause(string? timeoutText)
    {
        if (!State.MediaPauseEnabled && !State.PermissionDisclosureAccepted)
        {
            return ConfigActionResult.WithEffect(State, ConfigUiEffect.DisclosureRequired);
        }

        var previousState = State;
        State = State with
        {
            MediaPauseEnabled = !State.MediaPauseEnabled,
            TimeoutText = timeoutText ?? State.TimeoutText
        };

        return SaveState(rollbackState: previousState);
    }

    public ConfigActionResult UpdateTimeout(string? timeoutText)
    {
        State = State with { TimeoutText = timeoutText ?? string.Empty };
        return SaveState();
    }

    public ConfigActionResult RemoveMediaApp(string packageName, string? timeoutText)
    {
        var normalizedPackageName = PackageListParser.NormalizePackageName(packageName);
        State = State with
        {
            TimeoutText = timeoutText ?? State.TimeoutText,
            MediaAppBlockList = State.MediaAppBlockList
                .Where(item => !string.Equals(
                    PackageListParser.NormalizePackageName(item),
                    normalizedPackageName,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray()
        };

        var result = SaveState();
        return result.Saved
            ? ConfigActionResult.WithEffect(State, ConfigUiEffect.MediaAppRemoved, saved: true)
            : result;
    }

    public ConfigActionResult SaveSelectedMediaApps(
        IReadOnlyCollection<string> selectedPackages,
        string? timeoutText)
    {
        var normalizedSelection = NormalizePackageNames(selectedPackages);
        State = State with
        {
            TimeoutText = timeoutText ?? State.TimeoutText,
            MediaAppBlockList = normalizedSelection
        };

        var result = SaveState();
        return result.Saved
            ? ConfigActionResult.WithEffect(
                State,
                ConfigUiEffect.MediaAppsSelected,
                saved: true,
                selectedMediaAppCount: normalizedSelection.Count)
            : result;
    }

    private ConfigActionResult SaveState(ConfigUiState? rollbackState = null)
    {
        if (!TryReadTimeout(State.TimeoutText, out var timeoutMinutes, out var timeoutError))
        {
            if (rollbackState is not null)
            {
                State = rollbackState with { TimeoutText = State.TimeoutText };
            }

            return ConfigActionResult.WithEffect(State, timeoutError);
        }

        if ((State.IdleLockEnabled || State.MediaPauseEnabled) && !State.PermissionDisclosureAccepted)
        {
            if (rollbackState is not null)
            {
                State = rollbackState with { TimeoutText = State.TimeoutText };
            }

            return ConfigActionResult.WithEffect(State, ConfigUiEffect.DisclosureRequired);
        }

        var settings = _settingsStore.Load() with
        {
            PermissionDisclosureAccepted = State.PermissionDisclosureAccepted,
            IdleLockEnabled = State.IdleLockEnabled,
            TimeoutMinutes = timeoutMinutes,
            MediaPauseEnabled = State.MediaPauseEnabled,
            MediaAppBlockList = NormalizePackageNames(State.MediaAppBlockList)
        };

        _settingsStore.Save(settings);
        State = State with { MediaAppBlockList = settings.MediaAppBlockList };
        return ConfigActionResult.NoEffect(State, saved: true);
    }

    private ConfigUiState CreateState(IdleLockSettings settings)
    {
        return new ConfigUiState(
            settings.PermissionDisclosureAccepted,
            settings.PermissionDisclosureAccepted
                ? _getString(IdleLock.App.Resource.String.setup_disclosure_accepted)
                : _getString(IdleLock.App.Resource.String.setup_disclosure_body),
            DisclosureActionVisible: !settings.PermissionDisclosureAccepted,
            settings.IdleLockEnabled,
            settings.TimeoutMinutes.ToString(CultureInfo.InvariantCulture),
            settings.MediaPauseEnabled,
            NormalizePackageNames(settings.MediaAppBlockList));
    }

    private static bool TryReadTimeout(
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

    private static IReadOnlyList<string> NormalizePackageNames(IEnumerable<string> packageNames)
    {
        return packageNames
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
