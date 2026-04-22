using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

public sealed record ConfigUiState(
    bool PermissionDisclosureAccepted,
    string DisclosureText,
    bool DisclosureActionVisible,
    bool IdleLockEnabled,
    string TimeoutText,
    bool MediaPauseEnabled,
    IReadOnlyList<string> MediaAppBlockList);

public sealed record ConfigActionResult(
    ConfigUiState State,
    bool Saved,
    ConfigUiEffect Effect,
    int SelectedMediaAppCount = 0)
{
    public static ConfigActionResult NoEffect(ConfigUiState state, bool saved = false)
    {
        return new ConfigActionResult(state, saved, ConfigUiEffect.None);
    }

    public static ConfigActionResult WithEffect(
        ConfigUiState state,
        ConfigUiEffect effect,
        bool saved = false,
        int selectedMediaAppCount = 0)
    {
        return new ConfigActionResult(state, saved, effect, selectedMediaAppCount);
    }
}

public enum ConfigUiEffect
{
    None,
    AccessibilityRequired,
    DisclosureRequired,
    TimeoutNotNumber,
    TimeoutOutOfRange,
    PermissionDisclosureAccepted,
    MediaAppRemoved,
    MediaAppsSelected
}

public sealed class ConfigViewModel : ObservableObject
{
    private readonly IIdleLockSettingsStore _settingsStore;
    private readonly IPermissionStatusProvider _permissionStatusProvider;
    private readonly ITextProvider _text;
    private bool _permissionDisclosureAccepted;
    private string _disclosureText = string.Empty;
    private bool _disclosureActionVisible;
    private bool _idleLockEnabled;
    private string _timeoutText = string.Empty;
    private bool _mediaPauseEnabled;

    public ConfigViewModel(
        IIdleLockSettingsStore settingsStore,
        IPermissionStatusProvider permissionStatusProvider,
        ITextProvider text)
    {
        _settingsStore = settingsStore;
        _permissionStatusProvider = permissionStatusProvider;
        _text = text;

        AcceptPermissionDisclosureCommand = new RelayCommand(() => AcceptPermissionDisclosure());
        ToggleIdleLockCommand = new RelayCommand(() => ToggleIdleLock());
        ToggleMediaPauseCommand = new RelayCommand(() => ToggleMediaPause());
        SaveTimeoutCommand = new RelayCommand(() => SaveTimeout());
        RemoveMediaAppCommand = new RelayCommand<string>(packageName =>
        {
            if (!string.IsNullOrWhiteSpace(packageName))
            {
                RemoveMediaApp(packageName);
            }
        });
        OpenMediaPickerCommand = new RelayCommand(() => RaiseEffect(new UiEffect(UiEffectKind.OpenMediaAppPicker)));

        ApplyState(CreateState(_settingsStore.Load()));
    }

    public event EventHandler<UiEffect>? EffectRaised;

    public bool PermissionDisclosureAccepted
    {
        get => _permissionDisclosureAccepted;
        private set => SetProperty(ref _permissionDisclosureAccepted, value);
    }

    public string DisclosureText
    {
        get => _disclosureText;
        private set => SetProperty(ref _disclosureText, value);
    }

    public bool DisclosureActionVisible
    {
        get => _disclosureActionVisible;
        private set => SetProperty(ref _disclosureActionVisible, value);
    }

    public bool IdleLockEnabled
    {
        get => _idleLockEnabled;
        private set
        {
            if (SetProperty(ref _idleLockEnabled, value))
            {
                OnPropertyChanged(nameof(IdleLockStatusText));
            }
        }
    }

    public string IdleLockStatusText =>
        _text.Get(IdleLockEnabled ? AppText.StatusEnabled : AppText.StatusDisabled);

    public string TimeoutText
    {
        get => _timeoutText;
        set => SetProperty(ref _timeoutText, value);
    }

    public bool MediaPauseEnabled
    {
        get => _mediaPauseEnabled;
        private set
        {
            if (SetProperty(ref _mediaPauseEnabled, value))
            {
                OnPropertyChanged(nameof(MediaPauseStatusText));
            }
        }
    }

    public string MediaPauseStatusText =>
        _text.Get(MediaPauseEnabled ? AppText.StatusEnabled : AppText.StatusDisabled);

    public IReadOnlyList<string> MediaAppBlockListSnapshot => MediaAppBlockList.ToArray();

    public System.Collections.ObjectModel.ObservableCollection<string> MediaAppBlockList { get; } = [];

    public RelayCommand AcceptPermissionDisclosureCommand { get; }

    public RelayCommand ToggleIdleLockCommand { get; }

    public RelayCommand ToggleMediaPauseCommand { get; }

    public RelayCommand SaveTimeoutCommand { get; }

    public RelayCommand<string> RemoveMediaAppCommand { get; }

    public RelayCommand OpenMediaPickerCommand { get; }

    public ConfigUiState State => new(
        PermissionDisclosureAccepted,
        DisclosureText,
        DisclosureActionVisible,
        IdleLockEnabled,
        TimeoutText,
        MediaPauseEnabled,
        MediaAppBlockListSnapshot);

    public ConfigUiState Refresh()
    {
        var state = CreateState(_settingsStore.Load());
        ApplyState(state);
        return state;
    }

    public ConfigActionResult AcceptPermissionDisclosure()
    {
        var settings = _settingsStore.Load() with { PermissionDisclosureAccepted = true };
        _settingsStore.Save(settings);
        var result = ConfigActionResult.WithEffect(CreateState(settings), ConfigUiEffect.PermissionDisclosureAccepted, saved: true);
        ApplyResult(result, showEffects: true);
        return result;
    }

    public ConfigActionResult ToggleIdleLock()
    {
        if (!IdleLockEnabled)
        {
            if (!_permissionStatusProvider.AccessibilityEnabled)
            {
                var result = ConfigActionResult.WithEffect(State, ConfigUiEffect.AccessibilityRequired);
                ApplyResult(result, showEffects: true);
                return result;
            }

            if (!PermissionDisclosureAccepted)
            {
                var result = ConfigActionResult.WithEffect(State, ConfigUiEffect.DisclosureRequired);
                ApplyResult(result, showEffects: true);
                return result;
            }
        }

        var previousState = State;
        ApplyState(State with { IdleLockEnabled = !IdleLockEnabled });
        var saveResult = SaveState(rollbackState: previousState);
        ApplyResult(saveResult, showEffects: true);
        return saveResult;
    }

    public ConfigActionResult ToggleMediaPause()
    {
        if (!MediaPauseEnabled && !PermissionDisclosureAccepted)
        {
            var result = ConfigActionResult.WithEffect(State, ConfigUiEffect.DisclosureRequired);
            ApplyResult(result, showEffects: true);
            return result;
        }

        var previousState = State;
        ApplyState(State with { MediaPauseEnabled = !MediaPauseEnabled });
        var saveResult = SaveState(rollbackState: previousState);
        ApplyResult(saveResult, showEffects: true);
        return saveResult;
    }

    public ConfigActionResult SaveTimeout()
    {
        var result = SaveState();
        ApplyResult(result, showEffects: true);
        return result;
    }

    public ConfigActionResult RemoveMediaApp(string packageName)
    {
        var normalizedPackageName = PackageListParser.NormalizePackageName(packageName);
        ApplyState(State with
        {
            MediaAppBlockList = MediaAppBlockList
                .Where(item => !string.Equals(
                    PackageListParser.NormalizePackageName(item),
                    normalizedPackageName,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray()
        });

        var result = SaveState();
        var finalResult = result.Saved
            ? ConfigActionResult.WithEffect(State, ConfigUiEffect.MediaAppRemoved, saved: true)
            : result;
        ApplyResult(finalResult, showEffects: true);
        return finalResult;
    }

    public ConfigActionResult SaveSelectedMediaApps(IReadOnlyCollection<string> selectedPackages)
    {
        var normalizedSelection = NormalizePackageNames(selectedPackages);
        ApplyState(State with { MediaAppBlockList = normalizedSelection });

        var result = SaveState();
        var finalResult = result.Saved
            ? ConfigActionResult.WithEffect(
                State,
                ConfigUiEffect.MediaAppsSelected,
                saved: true,
                selectedMediaAppCount: normalizedSelection.Count)
            : result;
        ApplyResult(finalResult, showEffects: true);
        return finalResult;
    }

    private ConfigActionResult SaveState(ConfigUiState? rollbackState = null)
    {
        if (!TryReadTimeout(TimeoutText, out var timeoutMinutes, out var timeoutError))
        {
            if (rollbackState is not null)
            {
                ApplyState(rollbackState with { TimeoutText = TimeoutText });
            }

            return ConfigActionResult.WithEffect(State, timeoutError);
        }

        if ((IdleLockEnabled || MediaPauseEnabled) && !PermissionDisclosureAccepted)
        {
            if (rollbackState is not null)
            {
                ApplyState(rollbackState with { TimeoutText = TimeoutText });
            }

            return ConfigActionResult.WithEffect(State, ConfigUiEffect.DisclosureRequired);
        }

        var settings = _settingsStore.Load() with
        {
            PermissionDisclosureAccepted = PermissionDisclosureAccepted,
            IdleLockEnabled = IdleLockEnabled,
            TimeoutMinutes = timeoutMinutes,
            MediaPauseEnabled = MediaPauseEnabled,
            MediaAppBlockList = NormalizePackageNames(MediaAppBlockList)
        };

        _settingsStore.Save(settings);
        ApplyState(State with { MediaAppBlockList = settings.MediaAppBlockList });
        return ConfigActionResult.NoEffect(State, saved: true);
    }

    private void ApplyResult(ConfigActionResult result, bool showEffects)
    {
        ApplyState(result.State);
        if (showEffects)
        {
            EmitEffect(result);
        }
    }

    private void EmitEffect(ConfigActionResult result)
    {
        switch (result.Effect)
        {
            case ConfigUiEffect.None:
                break;
            case ConfigUiEffect.AccessibilityRequired:
                RaiseEffect(new UiEffect(
                    UiEffectKind.ShowAccessibilityRequiredDialog,
                    _text.Get(AppText.DialogAccessibilityRequiredMessage),
                    _text.Get(AppText.DialogAccessibilityRequiredTitle)));
                break;
            case ConfigUiEffect.DisclosureRequired:
                RaiseEffect(new UiEffect(UiEffectKind.ShowMessage, _text.Get(AppText.ErrorDisclosureRequired)));
                break;
            case ConfigUiEffect.TimeoutNotNumber:
                RaiseEffect(new UiEffect(UiEffectKind.ShowMessage, _text.Get(AppText.ErrorTimeoutNumber)));
                break;
            case ConfigUiEffect.TimeoutOutOfRange:
                RaiseEffect(new UiEffect(
                    UiEffectKind.ShowMessage,
                    _text.Format(
                        AppText.ErrorTimeoutRange,
                        IdleLockSettings.MinimumTimeoutMinutes,
                        IdleLockSettings.MaximumTimeoutMinutes)));
                break;
            case ConfigUiEffect.PermissionDisclosureAccepted:
                RaiseEffect(new UiEffect(UiEffectKind.ShowMessage, _text.Get(AppText.ToastDisclosureAccepted)));
                break;
            case ConfigUiEffect.MediaAppRemoved:
                RaiseEffect(new UiEffect(UiEffectKind.ShowMessage, _text.Get(AppText.ToastMediaAppUnblocked)));
                break;
            case ConfigUiEffect.MediaAppsSelected:
                RaiseEffect(new UiEffect(
                    UiEffectKind.ShowMessage,
                    _text.Format(AppText.ToastMediaAppsSelected, result.SelectedMediaAppCount)));
                break;
        }
    }

    private void RaiseEffect(UiEffect effect)
    {
        EffectRaised?.Invoke(this, effect);
    }

    private void ApplyState(ConfigUiState state)
    {
        PermissionDisclosureAccepted = state.PermissionDisclosureAccepted;
        DisclosureText = state.DisclosureText;
        DisclosureActionVisible = state.DisclosureActionVisible;
        IdleLockEnabled = state.IdleLockEnabled;
        TimeoutText = state.TimeoutText;
        MediaPauseEnabled = state.MediaPauseEnabled;
        ReplaceAll(MediaAppBlockList, NormalizePackageNames(state.MediaAppBlockList));
        OnPropertyChanged(nameof(MediaAppBlockListSnapshot));
    }

    private ConfigUiState CreateState(IdleLockSettings settings)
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
