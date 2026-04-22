using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

internal sealed class StatusViewModel
{
    private readonly IIdleLockSettingsStore _settingsStore;
    private readonly IIdleLockDiagnosticsStore _diagnosticsStore;
    private readonly IPermissionStatusProvider _permissionStatusProvider;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly Func<int, string> _getString;
    private readonly TimeSpan _monitoringStaleAfter;
    private readonly DiagnosticsTextFormatter _formatter;

    public StatusViewModel(
        IIdleLockSettingsStore settingsStore,
        IIdleLockDiagnosticsStore diagnosticsStore,
        IPermissionStatusProvider permissionStatusProvider,
        IDateTimeProvider dateTimeProvider,
        Func<int, string> getString,
        TimeSpan monitoringStaleAfter)
    {
        _settingsStore = settingsStore;
        _diagnosticsStore = diagnosticsStore;
        _permissionStatusProvider = permissionStatusProvider;
        _dateTimeProvider = dateTimeProvider;
        _getString = getString;
        _monitoringStaleAfter = monitoringStaleAfter;
        _formatter = new DiagnosticsTextFormatter(getString);
    }

    public StatusUiState Refresh()
    {
        return Create(
            _settingsStore.Load(),
            _diagnosticsStore.Load(),
            _permissionStatusProvider.AccessibilityEnabled,
            _permissionStatusProvider.MediaAccessEnabled,
            _dateTimeProvider.UtcNow);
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
                ? _getString(IdleLock.App.Resource.String.diagnostics_state_active)
                : _getString(IdleLock.App.Resource.String.diagnostics_state_inactive),
            _formatter.FormatInstant(diagnostics.LastMonitoringHeartbeatAt),
            diagnostics.ScreenOn
                ? _getString(IdleLock.App.Resource.String.diagnostics_screen_on)
                : _getString(IdleLock.App.Resource.String.diagnostics_screen_off),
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
                    ? _getString(IdleLock.App.Resource.String.diagnostics_never)
                    : string.Format(
                        _getString(IdleLock.App.Resource.String.logs_touch_detail_format),
                        touchCountValue)));
    }

    private ProtectionUiState CreateProtectionState(ProtectionStatusKind status)
    {
        return status switch
        {
            ProtectionStatusKind.ReviewPermissions => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_review_permissions),
                _getString(IdleLock.App.Resource.String.status_review_permissions_helper),
                StatusTone.Error),
            ProtectionStatusKind.IdleLockOff => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_idle_lock_off),
                _getString(IdleLock.App.Resource.String.status_idle_lock_off_helper),
                StatusTone.Muted),
            ProtectionStatusKind.AccessibilityRequired => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_accessibility_required),
                _getString(IdleLock.App.Resource.String.status_accessibility_required_helper),
                StatusTone.Error),
            ProtectionStatusKind.ServiceNotRunning => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_service_not_running),
                _getString(IdleLock.App.Resource.String.status_service_not_running_helper),
                StatusTone.Error),
            ProtectionStatusKind.LockUnsupported => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_lock_unsupported),
                _getString(IdleLock.App.Resource.String.status_lock_unsupported_helper),
                StatusTone.Error),
            ProtectionStatusKind.LockVerified => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_lock_verified),
                _getString(IdleLock.App.Resource.String.status_lock_verified_helper),
                StatusTone.Primary),
            _ => new ProtectionUiState(
                _getString(IdleLock.App.Resource.String.status_monitoring_ready),
                _getString(IdleLock.App.Resource.String.status_monitoring_ready_helper),
                StatusTone.Primary)
        };
    }

    private PermissionUiState CreatePermissionState(bool enabled)
    {
        return new PermissionUiState(
            enabled,
            enabled
                ? _getString(IdleLock.App.Resource.String.status_enabled)
                : _getString(IdleLock.App.Resource.String.status_disabled),
            enabled
                ? _getString(IdleLock.App.Resource.String.action_open_permission_settings)
                : _getString(IdleLock.App.Resource.String.action_enable_permission),
            enabled ? StatusTone.Primary : StatusTone.Error,
            HighlightAction: !enabled);
    }
}
