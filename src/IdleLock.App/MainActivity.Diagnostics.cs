using Android.Graphics;
using Android.Views;
using Android.Widget;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private void RefreshUi()
    {
        if (_settingsStore is null || _diagnosticsStore is null)
        {
            return;
        }

        var settings = _settingsStore.Load();

        _permissionDisclosureAccepted = settings.PermissionDisclosureAccepted;
        _idleLockEnabled = settings.IdleLockEnabled;
        _mediaPauseEnabled = settings.MediaPauseEnabled;
        _videoAppBlockList = settings.VideoAppBlockList;

        UpdateDisclosureStatus(settings);
        ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, _idleLockEnabled);
        ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, _mediaPauseEnabled);

        _isApplyingSettingsToControls = true;
        try
        {
            if (_timeoutInput is not null)
            {
                _timeoutInput.Text = settings.TimeoutMinutes.ToString();
            }
        }
        finally
        {
            _isApplyingSettingsToControls = false;
        }

        RenderVideoAppBlockList();
        RefreshDiagnosticsUi(settings);
    }

    private void RefreshDiagnosticsUi(IdleLockSettings? settings = null)
    {
        if (_diagnosticsStore is null)
        {
            return;
        }

        settings ??= _settingsStore?.Load() ?? IdleLockSettings.Defaults;
        var diagnostics = _diagnosticsStore.Load();
        var accessibilityEnabled = AndroidPermissionStatus.IsAccessibilityServiceEnabled(this);
        var mediaAccessEnabled = AndroidPermissionStatus.IsNotificationListenerEnabled(this);
        var monitoringReady = settings.IdleLockEnabled && diagnostics.MonitoringActive && IsMonitoringFresh(diagnostics);

        UpdateMonitoringStatus(monitoringReady);
        UpdateProtectionStatus(settings, diagnostics, accessibilityEnabled);
        UpdatePermissionStatus(_accessibilityStatusText, _accessibilityActionButton, accessibilityEnabled);
        UpdatePermissionStatus(_mediaStatusText, _mediaActionButton, mediaAccessEnabled);

        SetText(_monitoringValue, monitoringReady
            ? GetString(Resource.String.diagnostics_state_active)
            : GetString(Resource.String.diagnostics_state_inactive));
        SetText(_heartbeatValue, FormatInstant(diagnostics.LastMonitoringHeartbeatAt));
        SetText(_screenValue, diagnostics.ScreenOn
            ? GetString(Resource.String.diagnostics_screen_on)
            : GetString(Resource.String.diagnostics_screen_off));
        SetText(_lastTouchValue, FormatInstant(diagnostics.LastTouchAt));
        SetText(_touchCountValue, diagnostics.TouchEventCount.ToString("N0"));
        SetText(_lastLockValue, LocalizeLockOutcome(diagnostics.LastLockOutcome));
        SetText(_lastMediaPauseValue, LocalizeMediaPauseOutcome(diagnostics.LastMediaPauseOutcome));

        SetText(_logLockTime, FormatInstant(diagnostics.LastLockAttemptAt));
        SetText(_logLockDetail, LocalizeLockOutcome(diagnostics.LastLockOutcome));
        SetText(_logMediaTime, FormatInstant(diagnostics.LastMediaPauseAt));
        SetText(_logMediaDetail, LocalizeMediaPauseOutcome(diagnostics.LastMediaPauseOutcome));
        SetText(_logTouchTime, FormatInstant(diagnostics.LastTouchAt));
        SetText(_logTouchDetail, diagnostics.LastTouchAt is null
            ? GetString(Resource.String.diagnostics_never)
            : string.Format(GetString(Resource.String.logs_touch_detail_format), diagnostics.TouchEventCount.ToString("N0")));
    }

    private void RefreshDiagnosticsUiAndScheduleNext()
    {
        if (!_diagnosticsRefreshActive)
        {
            return;
        }

        RefreshDiagnosticsUi();
        ScheduleDiagnosticsRefresh();
    }

    private void ScheduleDiagnosticsRefresh()
    {
        if (!_diagnosticsRefreshActive || _diagnosticsRefreshHandler is null || _diagnosticsRefreshRunnable is null)
        {
            return;
        }

        _diagnosticsRefreshHandler.RemoveCallbacks(_diagnosticsRefreshRunnable);
        _diagnosticsRefreshHandler.PostDelayed(_diagnosticsRefreshRunnable, DiagnosticsRefreshIntervalMilliseconds);
    }

    private void StopDiagnosticsRefresh()
    {
        if (_diagnosticsRefreshRunnable is not null)
        {
            _diagnosticsRefreshHandler?.RemoveCallbacks(_diagnosticsRefreshRunnable);
        }
    }

    private void UpdateDisclosureStatus(IdleLockSettings settings)
    {
        SetText(_disclosureStatusText, settings.PermissionDisclosureAccepted
            ? GetString(Resource.String.setup_disclosure_accepted)
            : GetString(Resource.String.setup_disclosure_body));

        if (_disclosureActionButton is not null)
        {
            _disclosureActionButton.Visibility = settings.PermissionDisclosureAccepted ? ViewStates.Gone : ViewStates.Visible;
        }
    }

    private void UpdateMonitoringStatus(bool active)
    {
        if (_monitoringStatusPill is null || _monitoringStatusDot is null || _monitoringStatusText is null)
        {
            return;
        }

        _monitoringStatusPill.Background = CreateRoundRect(active ? PrimaryContainerColor : SurfaceContainerHighColor, 12);
        _monitoringStatusDot.Background = CreateRoundRect(active ? PrimaryColor : OutlineColor, 999);
        _monitoringStatusText.Text = active ? GetString(Resource.String.status_monitoring) : GetString(Resource.String.status_not_running);
        _monitoringStatusText.SetTextColor(active ? OnPrimaryContainerColor : MutedTextColor);
    }

    private void UpdateProtectionStatus(IdleLockSettings settings, IdleLockDiagnostics diagnostics, bool accessibilityEnabled)
    {
        var monitoringFresh = IsMonitoringFresh(diagnostics);
        var lockFailed = diagnostics.LastLockOutcome.Code == LockOutcomeCode.ActionFailedOrUnsupported;
        var lockVerified = diagnostics.LastLockOutcome.Code == LockOutcomeCode.ActionSent;

        string title;
        string helper;
        Color titleColor;

        if (!settings.PermissionDisclosureAccepted)
        {
            title = GetString(Resource.String.status_review_permissions);
            helper = GetString(Resource.String.status_review_permissions_helper);
            titleColor = ErrorColor;
        }
        else if (!settings.IdleLockEnabled)
        {
            title = GetString(Resource.String.status_idle_lock_off);
            helper = GetString(Resource.String.status_idle_lock_off_helper);
            titleColor = MutedTextColor;
        }
        else if (!accessibilityEnabled)
        {
            title = GetString(Resource.String.status_accessibility_required);
            helper = GetString(Resource.String.status_accessibility_required_helper);
            titleColor = ErrorColor;
        }
        else if (!diagnostics.MonitoringActive || !monitoringFresh)
        {
            title = GetString(Resource.String.status_service_not_running);
            helper = GetString(Resource.String.status_service_not_running_helper);
            titleColor = ErrorColor;
        }
        else if (lockFailed)
        {
            title = GetString(Resource.String.status_lock_unsupported);
            helper = GetString(Resource.String.status_lock_unsupported_helper);
            titleColor = ErrorColor;
        }
        else if (lockVerified)
        {
            title = GetString(Resource.String.status_lock_verified);
            helper = GetString(Resource.String.status_lock_verified_helper);
            titleColor = PrimaryColor;
        }
        else
        {
            title = GetString(Resource.String.status_monitoring_ready);
            helper = GetString(Resource.String.status_monitoring_ready_helper);
            titleColor = PrimaryColor;
        }

        SetText(_protectionTitle, title);
        SetText(_protectionHelper, helper);

        if (_protectionTitle is not null)
        {
            _protectionTitle.SetTextColor(titleColor);
        }
    }

    private void UpdatePermissionStatus(TextView? statusText, TextView? actionButton, bool enabled)
    {
        if (statusText is not null)
        {
            statusText.Text = enabled ? GetString(Resource.String.status_enabled) : GetString(Resource.String.status_disabled);
            statusText.SetTextColor(enabled ? PrimaryColor : ErrorColor);
        }

        if (actionButton is null)
        {
            return;
        }

        actionButton.Text = enabled
            ? GetString(Resource.String.action_open_permission_settings)
            : GetString(Resource.String.action_enable_permission);
        actionButton.SetTextColor(enabled ? PrimaryColor : OnSecondaryContainerColor);
        actionButton.Background = CreateRoundRect(enabled ? Color.Transparent : SecondaryContainerColor, 8);
    }

    private string LocalizeLockOutcome(LockOutcome outcome)
    {
        return outcome.Code switch
        {
            LockOutcomeCode.NoAttempt => GetString(Resource.String.outcome_no_lock_attempt),
            LockOutcomeCode.ScreenAlreadyOff => GetString(Resource.String.outcome_screen_already_off),
            LockOutcomeCode.ActionFailedOrUnsupported => GetString(Resource.String.outcome_lock_failed),
            LockOutcomeCode.ActionSent => GetString(Resource.String.outcome_lock_sent),
            _ => outcome.Detail ?? GetString(Resource.String.outcome_no_lock_attempt)
        };
    }

    private string LocalizeMediaPauseOutcome(MediaPauseOutcome outcome)
    {
        return outcome.Code switch
        {
            MediaPauseOutcomeCode.NoDecision => GetString(Resource.String.outcome_no_media_pause),
            MediaPauseOutcomeCode.Disabled => GetString(Resource.String.outcome_media_disabled),
            MediaPauseOutcomeCode.MissingPermission => GetString(Resource.String.outcome_media_permission_missing),
            MediaPauseOutcomeCode.ManagerUnavailable => GetString(Resource.String.outcome_media_manager_unavailable),
            MediaPauseOutcomeCode.SessionsUnavailable => GetString(Resource.String.outcome_media_sessions_unavailable),
            MediaPauseOutcomeCode.NoEligiblePlayback => GetString(Resource.String.outcome_no_eligible_playback),
            MediaPauseOutcomeCode.PauseAttempted => GetString(Resource.String.outcome_pause_attempted),
            MediaPauseOutcomeCode.ListenerConnected => GetString(Resource.String.outcome_media_listener_connected),
            MediaPauseOutcomeCode.ListenerDisconnected => GetString(Resource.String.outcome_media_listener_disconnected),
            _ => outcome.Detail ?? GetString(Resource.String.outcome_no_media_pause)
        };
    }

    private static bool IsMonitoringFresh(IdleLockDiagnostics diagnostics)
    {
        if (diagnostics.LastMonitoringHeartbeatAt is null)
        {
            return false;
        }

        var elapsed = DateTimeOffset.UtcNow - diagnostics.LastMonitoringHeartbeatAt.Value;
        return elapsed.TotalMilliseconds <= MonitoringStaleAfterMilliseconds;
    }

    private string FormatInstant(DateTimeOffset? instant)
    {
        return instant?.ToLocalTime().ToString("HH:mm:ss") ?? GetString(Resource.String.diagnostics_never);
    }

    private static void SetText(TextView? textView, string text)
    {
        if (textView is not null)
        {
            textView.Text = text;
        }
    }
}
