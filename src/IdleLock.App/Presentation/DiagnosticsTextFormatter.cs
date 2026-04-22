using IdleLock.Core.Diagnostics;

namespace IdleLock.App.Presentation;

internal sealed class DiagnosticsTextFormatter
{
    private readonly Func<int, string> _getString;

    public DiagnosticsTextFormatter(Func<int, string> getString)
    {
        _getString = getString;
    }

    public string FormatInstant(DateTimeOffset? instant)
    {
        return instant?.ToLocalTime().ToString("HH:mm:ss") ??
            _getString(IdleLock.App.Resource.String.diagnostics_never);
    }

    public string FormatLockOutcome(LockOutcome outcome)
    {
        return outcome.Code switch
        {
            LockOutcomeCode.NoAttempt => _getString(IdleLock.App.Resource.String.outcome_no_lock_attempt),
            LockOutcomeCode.ScreenAlreadyOff => _getString(IdleLock.App.Resource.String.outcome_screen_already_off),
            LockOutcomeCode.ActionFailedOrUnsupported => _getString(IdleLock.App.Resource.String.outcome_lock_failed),
            LockOutcomeCode.ActionSent => _getString(IdleLock.App.Resource.String.outcome_lock_sent),
            _ => outcome.Detail ?? _getString(IdleLock.App.Resource.String.outcome_no_lock_attempt)
        };
    }

    public string FormatMediaPauseOutcome(MediaPauseOutcome outcome)
    {
        return outcome.Code switch
        {
            MediaPauseOutcomeCode.NoDecision => _getString(IdleLock.App.Resource.String.outcome_no_media_pause),
            MediaPauseOutcomeCode.Disabled => _getString(IdleLock.App.Resource.String.outcome_media_disabled),
            MediaPauseOutcomeCode.MissingPermission => _getString(IdleLock.App.Resource.String.outcome_media_permission_missing),
            MediaPauseOutcomeCode.ManagerUnavailable => _getString(IdleLock.App.Resource.String.outcome_media_manager_unavailable),
            MediaPauseOutcomeCode.SessionsUnavailable => _getString(IdleLock.App.Resource.String.outcome_media_sessions_unavailable),
            MediaPauseOutcomeCode.NoEligiblePlayback => _getString(IdleLock.App.Resource.String.outcome_no_eligible_playback),
            MediaPauseOutcomeCode.PauseAttempted => _getString(IdleLock.App.Resource.String.outcome_pause_attempted),
            MediaPauseOutcomeCode.ListenerConnected => _getString(IdleLock.App.Resource.String.outcome_media_listener_connected),
            MediaPauseOutcomeCode.ListenerDisconnected => _getString(IdleLock.App.Resource.String.outcome_media_listener_disconnected),
            _ => outcome.Detail ?? _getString(IdleLock.App.Resource.String.outcome_no_media_pause)
        };
    }
}
