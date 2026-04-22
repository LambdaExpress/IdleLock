using IdleLock.Core.Diagnostics;
using IdleLock.Core.Idle;
using IdleLock.Core.Media;
using IdleLock.Core.Settings;
using Xunit;

namespace IdleLock.Tests;

public sealed class CoreBehaviorTests
{
    [Fact]
    public void DefaultsRequireExplicitOptIn()
    {
        Assert.False(IdleLockSettings.Defaults.PermissionDisclosureAccepted);
        Assert.False(IdleLockSettings.Defaults.IdleLockEnabled);
        Assert.False(IdleLockSettings.Defaults.MediaPauseEnabled);
    }

    [Fact]
    public void DiagnosticsDefaultsUseStructuredOutcomes()
    {
        var diagnostics = new IdleLockDiagnostics();

        Assert.Equal(LockOutcomeCode.NoAttempt, diagnostics.LastLockOutcome.Code);
        Assert.Equal(MediaPauseOutcomeCode.NoDecision, diagnostics.LastMediaPauseOutcome.Code);
    }

    [Fact]
    public void StatusEvaluatorRequiresAcceptedDisclosureFirst()
    {
        var now = DateTimeOffset.Parse("2026-04-22T00:00:00+00:00");
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true };
        var diagnostics = new IdleLockDiagnostics
        {
            MonitoringActive = true,
            LastMonitoringHeartbeatAt = now
        };

        var summary = IdleLockStatusEvaluator.Evaluate(
            settings,
            diagnostics,
            accessibilityEnabled: true,
            now,
            TimeSpan.FromSeconds(90));

        Assert.True(summary.MonitoringReady);
        Assert.Equal(ProtectionStatusKind.ReviewPermissions, summary.ProtectionStatus);
    }

    [Fact]
    public void StatusEvaluatorTreatsStaleHeartbeatAsServiceNotRunning()
    {
        var now = DateTimeOffset.Parse("2026-04-22T00:00:00+00:00");
        var settings = IdleLockSettings.Defaults with
        {
            PermissionDisclosureAccepted = true,
            IdleLockEnabled = true
        };
        var diagnostics = new IdleLockDiagnostics
        {
            MonitoringActive = true,
            LastMonitoringHeartbeatAt = now.AddSeconds(-91)
        };

        var summary = IdleLockStatusEvaluator.Evaluate(
            settings,
            diagnostics,
            accessibilityEnabled: true,
            now,
            TimeSpan.FromSeconds(90));

        Assert.False(summary.MonitoringReady);
        Assert.False(summary.MonitoringFresh);
        Assert.Equal(ProtectionStatusKind.ServiceNotRunning, summary.ProtectionStatus);
    }

    [Fact]
    public void StatusEvaluatorReportsUnsupportedLockAfterFreshService()
    {
        var now = DateTimeOffset.Parse("2026-04-22T00:00:00+00:00");
        var settings = IdleLockSettings.Defaults with
        {
            PermissionDisclosureAccepted = true,
            IdleLockEnabled = true
        };
        var diagnostics = new IdleLockDiagnostics
        {
            MonitoringActive = true,
            LastMonitoringHeartbeatAt = now,
            LastLockOutcome = LockOutcome.ActionFailedOrUnsupported
        };

        var summary = IdleLockStatusEvaluator.Evaluate(
            settings,
            diagnostics,
            accessibilityEnabled: true,
            now,
            TimeSpan.FromSeconds(90));

        Assert.True(summary.MonitoringReady);
        Assert.Equal(ProtectionStatusKind.LockUnsupported, summary.ProtectionStatus);
    }

    [Fact]
    public void TimeoutValidationRejectsOutOfRangeValues()
    {
        Assert.False(IdleLockSettings.ValidateTimeoutMinutes(0).IsValid);
        Assert.False(IdleLockSettings.ValidateTimeoutMinutes(IdleLockSettings.MaximumTimeoutMinutes + 1).IsValid);
        Assert.True(IdleLockSettings.ValidateTimeoutMinutes(IdleLockSettings.MinimumTimeoutMinutes).IsValid);
    }

    [Fact]
    public void IdlePolicyWaitsUntilTimeout()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };
        var evaluation = IdleLockPolicy.Evaluate(settings, true, true, 240_000, 0);

        Assert.False(evaluation.ShouldLock);
        Assert.Equal(LockDecisionReason.TimeoutNotElapsed, evaluation.Reason);
    }

    [Fact]
    public void IdlePolicyLocksWhenTimeoutElapses()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };
        var evaluation = IdleLockPolicy.Evaluate(settings, true, true, 300_000, 0);

        Assert.True(evaluation.ShouldLock);
        Assert.Equal(LockDecisionReason.ReadyToLock, evaluation.Reason);
    }

    [Fact]
    public void ActivityTrackerResetsTouchAndScreenState()
    {
        var tracker = new IdleActivityTracker();
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

        tracker.Start(0, screenOn: true);
        tracker.RecordTouch(30_000);
        Assert.False(tracker.Evaluate(settings, true, 70_000).ShouldLock);

        tracker.SetScreenState(screenOn: false, 120_000);
        var screenOffEvaluation = tracker.Evaluate(settings, true, 300_000);
        Assert.False(screenOffEvaluation.ShouldLock);
        Assert.Equal(LockDecisionReason.ScreenOff, screenOffEvaluation.Reason);

        tracker.SetScreenState(screenOn: true, 300_000);
        Assert.False(tracker.Evaluate(settings, true, 330_000).ShouldLock);
    }

    [Fact]
    public void ActivityTrackerDoesNotLockDuringActiveTouchInteraction()
    {
        var tracker = new IdleActivityTracker();
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

        tracker.Start(0, screenOn: true);
        tracker.BeginInteraction(10_000);

        var activeInteractionEvaluation = tracker.Evaluate(settings, true, 120_000);
        Assert.False(activeInteractionEvaluation.ShouldLock);
        Assert.Equal(LockDecisionReason.InteractionInProgress, activeInteractionEvaluation.Reason);

        tracker.EndInteraction(120_000);
        Assert.False(tracker.Evaluate(settings, true, 150_000).ShouldLock);
        Assert.True(tracker.Evaluate(settings, true, 180_000).ShouldLock);
    }

    [Fact]
    public void MonitoringPlannerStopsSchedulingWhenScreenIsOff()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

        var plan = IdleLockMonitoringPlanner.Plan(
            settings,
            accessibilityEnabled: true,
            screenOn: false,
            interactionInProgress: false,
            nowElapsedMilliseconds: 120_000,
            lastTouchElapsedMilliseconds: 0,
            maxEvaluationDelayMilliseconds: 30_000);

        Assert.Equal(IdleLockMonitoringAction.RecordScreenAlreadyOff, plan.Action);
        Assert.Null(plan.NextEvaluationDelayMilliseconds);
    }

    [Fact]
    public void MonitoringPlannerCapsNextEvaluationDelay()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };

        var plan = IdleLockMonitoringPlanner.Plan(
            settings,
            accessibilityEnabled: true,
            screenOn: true,
            interactionInProgress: false,
            nowElapsedMilliseconds: 60_000,
            lastTouchElapsedMilliseconds: 0,
            maxEvaluationDelayMilliseconds: 30_000);

        Assert.Equal(IdleLockMonitoringAction.None, plan.Action);
        Assert.Equal(30_000, plan.NextEvaluationDelayMilliseconds);
    }

    [Fact]
    public void MonitoringPlannerRequestsImmediateLockAndCreatesOutcome()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

        var plan = IdleLockMonitoringPlanner.Plan(
            settings,
            accessibilityEnabled: true,
            screenOn: true,
            interactionInProgress: false,
            nowElapsedMilliseconds: 60_000,
            lastTouchElapsedMilliseconds: 0,
            maxEvaluationDelayMilliseconds: 30_000);

        Assert.Equal(IdleLockMonitoringAction.LockScreen, plan.Action);
        Assert.Equal(0, plan.NextEvaluationDelayMilliseconds);
        Assert.Equal(LockOutcomeCode.ActionSent, IdleLockMonitoringPlanner.CreateLockOutcome(plan.Evaluation, true).Code);
        Assert.Equal(
            LockOutcomeCode.ActionFailedOrUnsupported,
            IdleLockMonitoringPlanner.CreateLockOutcome(plan.Evaluation, false).Code);
    }

    [Fact]
    public void SettingsStoreRoundTripsNormalizedBlockList()
    {
        var store = new MemorySettingsStore();
        var settings = IdleLockSettings.Defaults with
        {
            TimeoutMinutes = 10,
            MediaPauseEnabled = true,
            MediaAppBlockList = PackageListParser.Parse("com.video.app, COM.VIDEO.APP; org.example.player")
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(10, loaded.TimeoutMinutes);
        AssertSequence(["com.video.app", "org.example.player"], loaded.MediaAppBlockList);
    }

    [Fact]
    public void MediaPlannerSkipsBlockedPlayback()
    {
        var settings = IdleLockSettings.Defaults with
        {
            MediaPauseEnabled = true,
            MediaAppBlockList = PackageListParser.Parse("com.video.app")
        };

        var plan = MediaPausePlanner.Plan(
            settings,
            mediaAccessGranted: true,
            [new MediaSessionSnapshot("com.video.app", IsPlaying: true)]);

        Assert.Equal(MediaPausePlanKind.NoEligiblePlayback, plan.Kind);
        Assert.Empty(plan.EligibleSessions);
    }

    [Fact]
    public void MediaPlannerSelectsSingleUnblockedPlayingSession()
    {
        var plan = MediaPausePlanner.Plan(
            IdleLockSettings.Defaults with
            {
                MediaPauseEnabled = true,
                MediaAppBlockList = PackageListParser.Parse("com.blocked.app")
            },
            mediaAccessGranted: true,
            [new MediaSessionSnapshot("com.video.app", IsPlaying: true)]);

        Assert.Equal(MediaPausePlanKind.PauseEligiblePlayback, plan.Kind);
        var eligibleSession = Assert.Single(plan.EligibleSessions);
        Assert.Equal("com.video.app", eligibleSession.PackageName);
    }

    [Fact]
    public void MediaPlannerSelectsUnblockedPlayingSessions()
    {
        var settings = IdleLockSettings.Defaults with
        {
            MediaPauseEnabled = true,
            MediaAppBlockList = PackageListParser.Parse("com.blocked.app")
        };

        var plan = MediaPausePlanner.Plan(
            settings,
            mediaAccessGranted: true,
            [
                new MediaSessionSnapshot("com.blocked.app", IsPlaying: true),
                new MediaSessionSnapshot("com.video.app", IsPlaying: true),
                new MediaSessionSnapshot("com.video.app", IsPlaying: false),
                new MediaSessionSnapshot("com.audio.app", IsPlaying: true)
            ]);

        Assert.Equal(MediaPausePlanKind.PauseEligiblePlayback, plan.Kind);
        Assert.Equal(2, plan.EligibleSessions.Count);
        Assert.Equal("com.video.app", plan.EligibleSessions[0].PackageName);
        Assert.Equal("com.audio.app", plan.EligibleSessions[1].PackageName);
    }

    [Fact]
    public void MediaPlannerRequiresMediaAccess()
    {
        var plan = MediaPausePlanner.Plan(
            IdleLockSettings.Defaults with { MediaPauseEnabled = true },
            mediaAccessGranted: false,
            [new MediaSessionSnapshot("com.video.app", IsPlaying: true)]);

        Assert.Equal(MediaPausePlanKind.MissingPermission, plan.Kind);
        Assert.Empty(plan.EligibleSessions);
    }

    private static void AssertSequence<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        Assert.Equal(expected, actual);
    }
}

internal sealed class MemorySettingsStore : IIdleLockSettingsStore
{
    private IdleLockSettings _settings = IdleLockSettings.Defaults;

    public IdleLockSettings Load()
    {
        return _settings;
    }

    public void Save(IdleLockSettings settings)
    {
        var validation = IdleLockSettings.ValidateTimeoutMinutes(settings.TimeoutMinutes);
        if (!validation.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), validation.ErrorMessage);
        }

        _settings = settings with
        {
            MediaAppBlockList = PackageListParser.Parse(PackageListParser.Serialize(settings.MediaAppBlockList))
        };
    }
}
