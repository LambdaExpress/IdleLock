using Android.Graphics;
using Android.Views;
using Android.Widget;
using IdleLock.App.Presentation;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private void RefreshUi()
    {
        if (_configViewModel is null)
        {
            return;
        }

        var state = _configViewModel.Refresh();
        RenderConfig(state);
        RefreshDiagnosticsUi();
    }

    private void RefreshDiagnosticsUi()
    {
        if (_statusViewModel is null)
        {
            return;
        }

        RenderStatus(_statusViewModel.Refresh());
    }

    private void RenderConfig(ConfigUiState state)
    {
        UpdateDisclosureStatus(state);
        ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, state.IdleLockEnabled);
        ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, state.MediaPauseEnabled);

        _isApplyingSettingsToControls = true;
        try
        {
            if (_timeoutInput is not null)
            {
                _timeoutInput.Text = state.TimeoutText;
            }
        }
        finally
        {
            _isApplyingSettingsToControls = false;
        }

        RenderMediaAppBlockList(state.MediaAppBlockList);
    }

    private void UpdateDisclosureStatus(ConfigUiState state)
    {
        SetText(_disclosureStatusText, state.DisclosureText);

        if (_disclosureActionButton is not null)
        {
            _disclosureActionButton.Visibility = state.DisclosureActionVisible ? ViewStates.Visible : ViewStates.Gone;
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

    private void RenderStatus(StatusUiState state)
    {
        UpdateMonitoringStatus(state.MonitoringReady);
        UpdateProtectionStatus(state.Protection);
        UpdatePermissionStatus(_accessibilityStatusText, _accessibilityActionButton, state.AccessibilityPermission);
        UpdatePermissionStatus(_mediaStatusText, _mediaActionButton, state.MediaPermission);

        SetText(_monitoringValue, state.MonitoringValue);
        SetText(_heartbeatValue, state.HeartbeatValue);
        SetText(_screenValue, state.ScreenValue);
        SetText(_lastTouchValue, state.LastTouchValue);
        SetText(_touchCountValue, state.TouchCountValue);
        SetText(_lastLockValue, state.LastLockValue);
        SetText(_lastMediaPauseValue, state.LastMediaPauseValue);

        SetText(_logLockTime, state.Logs.LockTime);
        SetText(_logLockDetail, state.Logs.LockDetail);
        SetText(_logMediaTime, state.Logs.MediaTime);
        SetText(_logMediaDetail, state.Logs.MediaDetail);
        SetText(_logTouchTime, state.Logs.TouchTime);
        SetText(_logTouchDetail, state.Logs.TouchDetail);
    }

    private void UpdateProtectionStatus(ProtectionUiState state)
    {
        SetText(_protectionTitle, state.Title);
        SetText(_protectionHelper, state.Helper);

        if (_protectionTitle is not null)
        {
            _protectionTitle.SetTextColor(ResolveToneColor(state.Tone));
        }
    }

    private void UpdatePermissionStatus(TextView? statusText, TextView? actionButton, PermissionUiState state)
    {
        if (statusText is not null)
        {
            statusText.Text = state.StatusText;
            statusText.SetTextColor(ResolveToneColor(state.StatusTone));
        }

        if (actionButton is null)
        {
            return;
        }

        actionButton.Text = state.ActionText;
        actionButton.SetTextColor(state.HighlightAction ? OnSecondaryContainerColor : PrimaryColor);
        actionButton.Background = CreateRoundRect(state.HighlightAction ? SecondaryContainerColor : Color.Transparent, 8);
    }

    private Color ResolveToneColor(StatusTone tone)
    {
        return tone switch
        {
            StatusTone.Primary => PrimaryColor,
            StatusTone.Error => ErrorColor,
            _ => MutedTextColor
        };
    }

    private static void SetText(TextView? textView, string text)
    {
        if (textView is not null)
        {
            textView.Text = text;
        }
    }
}
