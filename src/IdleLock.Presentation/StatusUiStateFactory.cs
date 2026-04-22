using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

public sealed class StatusUiStateFactory
{
    private readonly ITextProvider _text;
    private readonly TimeSpan _monitoringStaleAfter;
    private readonly DiagnosticsTextFormatter _formatter;

    public StatusUiStateFactory(ITextProvider text, TimeSpan monitoringStaleAfter)
    {
        _text = text;
        _monitoringStaleAfter = monitoringStaleAfter;
        _formatter = new DiagnosticsTextFormatter(text);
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
}
