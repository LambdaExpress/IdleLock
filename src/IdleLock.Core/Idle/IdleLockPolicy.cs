using IdleLock.Core.Settings;

namespace IdleLock.Core.Idle;

public static class IdleLockPolicy
{
    public static LockEvaluation Evaluate(
        IdleLockSettings settings,
        bool accessibilityEnabled,
        bool screenOn,
        long nowElapsedMilliseconds,
        long lastTouchElapsedMilliseconds,
        bool interactionInProgress = false)
    {
        if (!settings.IdleLockEnabled)
        {
            return LockEvaluation.NotReady(LockDecisionReason.MonitoringDisabled);
        }

        if (!accessibilityEnabled)
        {
            return LockEvaluation.NotReady(LockDecisionReason.AccessibilityDisabled);
        }

        if (!screenOn)
        {
            return LockEvaluation.NotReady(LockDecisionReason.ScreenOff);
        }

        if (interactionInProgress)
        {
            return LockEvaluation.NotReady(LockDecisionReason.InteractionInProgress);
        }

        var timeoutValidation = IdleLockSettings.ValidateTimeoutMinutes(settings.TimeoutMinutes);
        if (!timeoutValidation.IsValid)
        {
            return LockEvaluation.NotReady(LockDecisionReason.InvalidTimeout);
        }

        var idleMilliseconds = Math.Max(0, nowElapsedMilliseconds - lastTouchElapsedMilliseconds);
        var idleDuration = TimeSpan.FromMilliseconds(idleMilliseconds);
        var timeout = TimeSpan.FromMinutes(settings.TimeoutMinutes);

        if (idleDuration < timeout)
        {
            return new LockEvaluation(false, LockDecisionReason.TimeoutNotElapsed, idleDuration, timeout - idleDuration);
        }

        return new LockEvaluation(true, LockDecisionReason.ReadyToLock, idleDuration, TimeSpan.Zero);
    }
}

public sealed record LockEvaluation(
    bool ShouldLock,
    LockDecisionReason Reason,
    TimeSpan IdleDuration,
    TimeSpan Remaining)
{
    public static LockEvaluation NotReady(LockDecisionReason reason)
    {
        return new LockEvaluation(false, reason, TimeSpan.Zero, TimeSpan.Zero);
    }
}

public enum LockDecisionReason
{
    ReadyToLock,
    TimeoutNotElapsed,
    MonitoringDisabled,
    AccessibilityDisabled,
    ScreenOff,
    InvalidTimeout,
    InteractionInProgress
}
