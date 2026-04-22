using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.Core.Idle;

public static class IdleLockMonitoringPlanner
{
    public static IdleLockMonitoringPlan Plan(
        IdleLockSettings settings,
        bool accessibilityEnabled,
        bool screenOn,
        bool interactionInProgress,
        long nowElapsedMilliseconds,
        long lastTouchElapsedMilliseconds,
        long maxEvaluationDelayMilliseconds)
    {
        var evaluation = IdleLockPolicy.Evaluate(
            settings,
            accessibilityEnabled,
            screenOn,
            nowElapsedMilliseconds,
            lastTouchElapsedMilliseconds,
            interactionInProgress);

        return new IdleLockMonitoringPlan(
            evaluation,
            DetermineAction(evaluation),
            DetermineNextEvaluationDelay(evaluation, maxEvaluationDelayMilliseconds));
    }

    public static LockOutcome CreateLockOutcome(LockEvaluation evaluation, bool lockActionSucceeded)
    {
        if (!evaluation.ShouldLock)
        {
            throw new ArgumentException("A lock outcome can only be created for a lock-ready evaluation.", nameof(evaluation));
        }

        return lockActionSucceeded
            ? LockOutcome.ActionSent(evaluation.IdleDuration)
            : LockOutcome.ActionFailedOrUnsupported;
    }

    private static IdleLockMonitoringAction DetermineAction(LockEvaluation evaluation)
    {
        if (evaluation.ShouldLock)
        {
            return IdleLockMonitoringAction.LockScreen;
        }

        return evaluation.Reason == LockDecisionReason.ScreenOff
            ? IdleLockMonitoringAction.RecordScreenAlreadyOff
            : IdleLockMonitoringAction.None;
    }

    private static long? DetermineNextEvaluationDelay(
        LockEvaluation evaluation,
        long maxEvaluationDelayMilliseconds)
    {
        if (maxEvaluationDelayMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEvaluationDelayMilliseconds));
        }

        if (evaluation.Reason is LockDecisionReason.MonitoringDisabled or
            LockDecisionReason.InvalidTimeout or
            LockDecisionReason.ScreenOff)
        {
            return null;
        }

        if (evaluation.ShouldLock)
        {
            return 0;
        }

        return Math.Min(
            maxEvaluationDelayMilliseconds,
            Math.Max(1_000, Convert.ToInt64(evaluation.Remaining.TotalMilliseconds)));
    }
}

public sealed record IdleLockMonitoringPlan(
    LockEvaluation Evaluation,
    IdleLockMonitoringAction Action,
    long? NextEvaluationDelayMilliseconds);

public enum IdleLockMonitoringAction
{
    None,
    RecordScreenAlreadyOff,
    LockScreen
}
