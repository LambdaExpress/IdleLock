using System.Globalization;

namespace IdleLock.Core.Diagnostics;

public sealed record IdleLockDiagnostics
{
    public DateTimeOffset? LastTouchAt { get; init; }
    public DateTimeOffset? LastMonitoringHeartbeatAt { get; init; }
    public DateTimeOffset? LastLockAttemptAt { get; init; }
    public LockOutcome LastLockOutcome { get; init; } = LockOutcome.NoAttempt;
    public DateTimeOffset? LastMediaPauseAt { get; init; }
    public MediaPauseOutcome LastMediaPauseOutcome { get; init; } = MediaPauseOutcome.NoDecision;
    public long TouchEventCount { get; init; }
    public bool MonitoringActive { get; init; }
    public bool ScreenOn { get; init; } = true;
}

public sealed record LockOutcome(LockOutcomeCode Code, string? Detail = null)
{
    public static LockOutcome NoAttempt { get; } = new(LockOutcomeCode.NoAttempt);
    public static LockOutcome ScreenAlreadyOff { get; } = new(LockOutcomeCode.ScreenAlreadyOff);
    public static LockOutcome ActionFailedOrUnsupported { get; } = new(LockOutcomeCode.ActionFailedOrUnsupported);

    public static LockOutcome ActionSent(TimeSpan idleDuration)
    {
        return new LockOutcome(
            LockOutcomeCode.ActionSent,
            idleDuration.TotalMinutes.ToString("F1", CultureInfo.InvariantCulture));
    }
}

public enum LockOutcomeCode
{
    NoAttempt,
    ScreenAlreadyOff,
    ActionFailedOrUnsupported,
    ActionSent
}

public sealed record MediaPauseOutcome(MediaPauseOutcomeCode Code, string? Detail = null)
{
    public static MediaPauseOutcome NoDecision { get; } = new(MediaPauseOutcomeCode.NoDecision);
    public static MediaPauseOutcome Disabled { get; } = new(MediaPauseOutcomeCode.Disabled);
    public static MediaPauseOutcome MissingPermission { get; } = new(MediaPauseOutcomeCode.MissingPermission);
    public static MediaPauseOutcome ManagerUnavailable { get; } = new(MediaPauseOutcomeCode.ManagerUnavailable);
    public static MediaPauseOutcome NoEligiblePlayback { get; } = new(MediaPauseOutcomeCode.NoEligiblePlayback);
    public static MediaPauseOutcome ListenerConnected { get; } = new(MediaPauseOutcomeCode.ListenerConnected);
    public static MediaPauseOutcome ListenerDisconnected { get; } = new(MediaPauseOutcomeCode.ListenerDisconnected);

    public static MediaPauseOutcome SessionsUnavailable(string detail)
    {
        return new MediaPauseOutcome(MediaPauseOutcomeCode.SessionsUnavailable, detail);
    }

    public static MediaPauseOutcome PauseAttempted(int attemptedSessions, string? failureSummary = null)
    {
        var detail = attemptedSessions.ToString(CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(failureSummary))
        {
            detail = $"{detail}: {failureSummary}";
        }

        return new MediaPauseOutcome(MediaPauseOutcomeCode.PauseAttempted, detail);
    }
}

public enum MediaPauseOutcomeCode
{
    NoDecision,
    Disabled,
    MissingPermission,
    ManagerUnavailable,
    SessionsUnavailable,
    NoEligiblePlayback,
    PauseAttempted,
    ListenerConnected,
    ListenerDisconnected
}
