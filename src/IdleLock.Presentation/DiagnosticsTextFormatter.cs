using IdleLock.Core.Diagnostics;

namespace IdleLock.App.Presentation;

public sealed class DiagnosticsTextFormatter
{
    private readonly ITextProvider _text;

    public DiagnosticsTextFormatter(ITextProvider text)
    {
        _text = text;
    }

    public string FormatInstant(DateTimeOffset? instant)
    {
        return instant?.ToLocalTime().ToString("HH:mm:ss") ??
            _text.Get(AppText.DiagnosticsNever);
    }

    public string FormatLockOutcome(LockOutcome outcome)
    {
        return outcome.Code switch
        {
            LockOutcomeCode.NoAttempt => _text.Get(AppText.OutcomeNoLockAttempt),
            LockOutcomeCode.ScreenAlreadyOff => _text.Get(AppText.OutcomeScreenAlreadyOff),
            LockOutcomeCode.ActionFailedOrUnsupported => _text.Get(AppText.OutcomeLockFailed),
            LockOutcomeCode.ActionSent => _text.Get(AppText.OutcomeLockSent),
            _ => outcome.Detail ?? _text.Get(AppText.OutcomeNoLockAttempt)
        };
    }

    public string FormatMediaPauseOutcome(MediaPauseOutcome outcome)
    {
        return outcome.Code switch
        {
            MediaPauseOutcomeCode.NoDecision => _text.Get(AppText.OutcomeNoMediaPause),
            MediaPauseOutcomeCode.Disabled => _text.Get(AppText.OutcomeMediaDisabled),
            MediaPauseOutcomeCode.MissingPermission => _text.Get(AppText.OutcomeMediaPermissionMissing),
            MediaPauseOutcomeCode.ManagerUnavailable => _text.Get(AppText.OutcomeMediaManagerUnavailable),
            MediaPauseOutcomeCode.SessionsUnavailable => _text.Get(AppText.OutcomeMediaSessionsUnavailable),
            MediaPauseOutcomeCode.NoEligiblePlayback => _text.Get(AppText.OutcomeNoEligiblePlayback),
            MediaPauseOutcomeCode.PauseAttempted => _text.Get(AppText.OutcomePauseAttempted),
            MediaPauseOutcomeCode.ListenerConnected => _text.Get(AppText.OutcomeMediaListenerConnected),
            MediaPauseOutcomeCode.ListenerDisconnected => _text.Get(AppText.OutcomeMediaListenerDisconnected),
            _ => outcome.Detail ?? _text.Get(AppText.OutcomeNoMediaPause)
        };
    }
}
