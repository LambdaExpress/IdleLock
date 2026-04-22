using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

public sealed class StatusViewModel : ObservableObject
{
    private readonly IIdleLockSettingsStore _settingsStore;
    private readonly IIdleLockDiagnosticsStore _diagnosticsStore;
    private readonly IPermissionStatusProvider _permissionStatusProvider;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ITextProvider _text;
    private readonly TimeSpan _monitoringStaleAfter;
    private readonly DiagnosticsTextFormatter _formatter;
    private bool _monitoringReady;
    private string _monitoringStatusText = string.Empty;
    private string _protectionTitle = string.Empty;
    private string _protectionHelper = string.Empty;
    private StatusTone _protectionTone;
    private string _accessibilityStatusText = string.Empty;
    private string _accessibilityActionText = string.Empty;
    private StatusTone _accessibilityStatusTone;
    private bool _accessibilityHighlightAction;
    private string _mediaStatusText = string.Empty;
    private string _mediaActionText = string.Empty;
    private StatusTone _mediaStatusTone;
    private bool _mediaHighlightAction;
    private string _monitoringValue = string.Empty;
    private string _heartbeatValue = string.Empty;
    private string _screenValue = string.Empty;
    private string _lastTouchValue = string.Empty;
    private string _touchCountValue = string.Empty;
    private string _lastLockValue = string.Empty;
    private string _lastMediaPauseValue = string.Empty;
    private string _logLockTime = string.Empty;
    private string _logLockDetail = string.Empty;
    private string _logMediaTime = string.Empty;
    private string _logMediaDetail = string.Empty;
    private string _logTouchTime = string.Empty;
    private string _logTouchDetail = string.Empty;

    public StatusViewModel(
        IIdleLockSettingsStore settingsStore,
        IIdleLockDiagnosticsStore diagnosticsStore,
        IPermissionStatusProvider permissionStatusProvider,
        IDateTimeProvider dateTimeProvider,
        ITextProvider text,
        TimeSpan monitoringStaleAfter)
    {
        _settingsStore = settingsStore;
        _diagnosticsStore = diagnosticsStore;
        _permissionStatusProvider = permissionStatusProvider;
        _dateTimeProvider = dateTimeProvider;
        _text = text;
        _monitoringStaleAfter = monitoringStaleAfter;
        _formatter = new DiagnosticsTextFormatter(text);

        RefreshCommand = new RelayCommand(() => Refresh());
        OpenAccessibilitySettingsCommand = new RelayCommand(() =>
            RaiseEffect(new UiEffect(UiEffectKind.OpenAccessibilitySettings)));
        OpenNotificationSettingsCommand = new RelayCommand(() =>
            RaiseEffect(new UiEffect(UiEffectKind.OpenNotificationListenerSettings)));

        Refresh();
    }

    public event EventHandler<UiEffect>? EffectRaised;

    public RelayCommand RefreshCommand { get; }

    public RelayCommand OpenAccessibilitySettingsCommand { get; }

    public RelayCommand OpenNotificationSettingsCommand { get; }

    public bool MonitoringReady
    {
        get => _monitoringReady;
        private set => SetProperty(ref _monitoringReady, value);
    }

    public string MonitoringStatusText
    {
        get => _monitoringStatusText;
        private set => SetProperty(ref _monitoringStatusText, value);
    }

    public string ProtectionTitle
    {
        get => _protectionTitle;
        private set => SetProperty(ref _protectionTitle, value);
    }

    public string ProtectionHelper
    {
        get => _protectionHelper;
        private set => SetProperty(ref _protectionHelper, value);
    }

    public StatusTone ProtectionTone
    {
        get => _protectionTone;
        private set => SetProperty(ref _protectionTone, value);
    }

    public string AccessibilityStatusText
    {
        get => _accessibilityStatusText;
        private set => SetProperty(ref _accessibilityStatusText, value);
    }

    public string AccessibilityActionText
    {
        get => _accessibilityActionText;
        private set => SetProperty(ref _accessibilityActionText, value);
    }

    public StatusTone AccessibilityStatusTone
    {
        get => _accessibilityStatusTone;
        private set => SetProperty(ref _accessibilityStatusTone, value);
    }

    public bool AccessibilityHighlightAction
    {
        get => _accessibilityHighlightAction;
        private set => SetProperty(ref _accessibilityHighlightAction, value);
    }

    public string MediaStatusText
    {
        get => _mediaStatusText;
        private set => SetProperty(ref _mediaStatusText, value);
    }

    public string MediaActionText
    {
        get => _mediaActionText;
        private set => SetProperty(ref _mediaActionText, value);
    }

    public StatusTone MediaStatusTone
    {
        get => _mediaStatusTone;
        private set => SetProperty(ref _mediaStatusTone, value);
    }

    public bool MediaHighlightAction
    {
        get => _mediaHighlightAction;
        private set => SetProperty(ref _mediaHighlightAction, value);
    }

    public string MonitoringValue
    {
        get => _monitoringValue;
        private set => SetProperty(ref _monitoringValue, value);
    }

    public string HeartbeatValue
    {
        get => _heartbeatValue;
        private set => SetProperty(ref _heartbeatValue, value);
    }

    public string ScreenValue
    {
        get => _screenValue;
        private set => SetProperty(ref _screenValue, value);
    }

    public string LastTouchValue
    {
        get => _lastTouchValue;
        private set => SetProperty(ref _lastTouchValue, value);
    }

    public string TouchCountValue
    {
        get => _touchCountValue;
        private set => SetProperty(ref _touchCountValue, value);
    }

    public string LastLockValue
    {
        get => _lastLockValue;
        private set => SetProperty(ref _lastLockValue, value);
    }

    public string LastMediaPauseValue
    {
        get => _lastMediaPauseValue;
        private set => SetProperty(ref _lastMediaPauseValue, value);
    }

    public string LogLockTime
    {
        get => _logLockTime;
        private set => SetProperty(ref _logLockTime, value);
    }

    public string LogLockDetail
    {
        get => _logLockDetail;
        private set => SetProperty(ref _logLockDetail, value);
    }

    public string LogMediaTime
    {
        get => _logMediaTime;
        private set => SetProperty(ref _logMediaTime, value);
    }

    public string LogMediaDetail
    {
        get => _logMediaDetail;
        private set => SetProperty(ref _logMediaDetail, value);
    }

    public string LogTouchTime
    {
        get => _logTouchTime;
        private set => SetProperty(ref _logTouchTime, value);
    }

    public string LogTouchDetail
    {
        get => _logTouchDetail;
        private set => SetProperty(ref _logTouchDetail, value);
    }

    public StatusUiState Refresh()
    {
        var state = Create(
            _settingsStore.Load(),
            _diagnosticsStore.Load(),
            _permissionStatusProvider.AccessibilityEnabled,
            _permissionStatusProvider.MediaAccessEnabled,
            _dateTimeProvider.UtcNow);

        ApplyState(state);
        return state;
    }

    public StatusUiState Create(
        IdleLockSettings settings,
        IdleLockDiagnostics diagnostics,
        bool accessibilityEnabled,
        bool mediaAccessEnabled,
        DateTimeOffset now)
    {
        var summary = IdleLockStatusEvaluator.Evaluate(
            settings,
            diagnostics,
            accessibilityEnabled,
            now,
            _monitoringStaleAfter);

        var lastLockValue = _formatter.FormatLockOutcome(diagnostics.LastLockOutcome);
        var lastMediaPauseValue = _formatter.FormatMediaPauseOutcome(diagnostics.LastMediaPauseOutcome);
        var lastTouchValue = _formatter.FormatInstant(diagnostics.LastTouchAt);
        var touchCountValue = diagnostics.TouchEventCount.ToString("N0");

        return new StatusUiState(
            summary.MonitoringReady,
            CreateProtectionState(summary.ProtectionStatus),
            CreatePermissionState(accessibilityEnabled),
            CreatePermissionState(mediaAccessEnabled),
            summary.MonitoringReady
                ? _text.Get(AppText.DiagnosticsStateActive)
                : _text.Get(AppText.DiagnosticsStateInactive),
            _formatter.FormatInstant(diagnostics.LastMonitoringHeartbeatAt),
            diagnostics.ScreenOn
                ? _text.Get(AppText.DiagnosticsScreenOn)
                : _text.Get(AppText.DiagnosticsScreenOff),
            lastTouchValue,
            touchCountValue,
            lastLockValue,
            lastMediaPauseValue,
            new LogsUiState(
                _formatter.FormatInstant(diagnostics.LastLockAttemptAt),
                lastLockValue,
                _formatter.FormatInstant(diagnostics.LastMediaPauseAt),
                lastMediaPauseValue,
                lastTouchValue,
                diagnostics.LastTouchAt is null
                    ? _text.Get(AppText.DiagnosticsNever)
                    : _text.Format(AppText.LogsTouchDetailFormat, touchCountValue)));
    }

    private void ApplyState(StatusUiState state)
    {
        MonitoringReady = state.MonitoringReady;
        MonitoringStatusText = _text.Get(state.MonitoringReady ? AppText.StatusMonitoring : AppText.StatusNotRunning);
        ProtectionTitle = state.Protection.Title;
        ProtectionHelper = state.Protection.Helper;
        ProtectionTone = state.Protection.Tone;
        AccessibilityStatusText = state.AccessibilityPermission.StatusText;
        AccessibilityActionText = state.AccessibilityPermission.ActionText;
        AccessibilityStatusTone = state.AccessibilityPermission.StatusTone;
        AccessibilityHighlightAction = state.AccessibilityPermission.HighlightAction;
        MediaStatusText = state.MediaPermission.StatusText;
        MediaActionText = state.MediaPermission.ActionText;
        MediaStatusTone = state.MediaPermission.StatusTone;
        MediaHighlightAction = state.MediaPermission.HighlightAction;
        MonitoringValue = state.MonitoringValue;
        HeartbeatValue = state.HeartbeatValue;
        ScreenValue = state.ScreenValue;
        LastTouchValue = state.LastTouchValue;
        TouchCountValue = state.TouchCountValue;
        LastLockValue = state.LastLockValue;
        LastMediaPauseValue = state.LastMediaPauseValue;
        LogLockTime = state.Logs.LockTime;
        LogLockDetail = state.Logs.LockDetail;
        LogMediaTime = state.Logs.MediaTime;
        LogMediaDetail = state.Logs.MediaDetail;
        LogTouchTime = state.Logs.TouchTime;
        LogTouchDetail = state.Logs.TouchDetail;
    }

    private ProtectionUiState CreateProtectionState(ProtectionStatusKind status)
    {
        return status switch
        {
            ProtectionStatusKind.ReviewPermissions => new ProtectionUiState(
                _text.Get(AppText.StatusReviewPermissions),
                _text.Get(AppText.StatusReviewPermissionsHelper),
                StatusTone.Error),
            ProtectionStatusKind.IdleLockOff => new ProtectionUiState(
                _text.Get(AppText.StatusIdleLockOff),
                _text.Get(AppText.StatusIdleLockOffHelper),
                StatusTone.Muted),
            ProtectionStatusKind.AccessibilityRequired => new ProtectionUiState(
                _text.Get(AppText.StatusAccessibilityRequired),
                _text.Get(AppText.StatusAccessibilityRequiredHelper),
                StatusTone.Error),
            ProtectionStatusKind.ServiceNotRunning => new ProtectionUiState(
                _text.Get(AppText.StatusServiceNotRunning),
                _text.Get(AppText.StatusServiceNotRunningHelper),
                StatusTone.Error),
            ProtectionStatusKind.LockUnsupported => new ProtectionUiState(
                _text.Get(AppText.StatusLockUnsupported),
                _text.Get(AppText.StatusLockUnsupportedHelper),
                StatusTone.Error),
            ProtectionStatusKind.LockVerified => new ProtectionUiState(
                _text.Get(AppText.StatusLockVerified),
                _text.Get(AppText.StatusLockVerifiedHelper),
                StatusTone.Primary),
            _ => new ProtectionUiState(
                _text.Get(AppText.StatusMonitoringReady),
                _text.Get(AppText.StatusMonitoringReadyHelper),
                StatusTone.Primary)
        };
    }

    private PermissionUiState CreatePermissionState(bool enabled)
    {
        return new PermissionUiState(
            enabled,
            enabled
                ? _text.Get(AppText.StatusEnabled)
                : _text.Get(AppText.StatusDisabled),
            enabled
                ? _text.Get(AppText.ActionOpenPermissionSettings)
                : _text.Get(AppText.ActionEnablePermission),
            enabled ? StatusTone.Primary : StatusTone.Error,
            HighlightAction: !enabled);
    }

    private void RaiseEffect(UiEffect effect)
    {
        EffectRaised?.Invoke(this, effect);
    }
}
