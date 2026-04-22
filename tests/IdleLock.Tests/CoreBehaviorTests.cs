using IdleLock.Core.Diagnostics;
using IdleLock.Core.Idle;
using IdleLock.Core.Media;
using IdleLock.Core.Settings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IdleLock.Tests;

[TestClass]
public sealed class CoreBehaviorTests
{
    [TestMethod]
    public void DefaultsRequireExplicitOptIn()
    {
        Assert.IsFalse(IdleLockSettings.Defaults.PermissionDisclosureAccepted);
        Assert.IsFalse(IdleLockSettings.Defaults.IdleLockEnabled);
        Assert.IsFalse(IdleLockSettings.Defaults.MediaPauseEnabled);
    }

    [TestMethod]
    public void DiagnosticsDefaultsUseStructuredOutcomes()
    {
        var diagnostics = new IdleLockDiagnostics();

        Assert.AreEqual(LockOutcomeCode.NoAttempt, diagnostics.LastLockOutcome.Code);
        Assert.AreEqual(MediaPauseOutcomeCode.NoDecision, diagnostics.LastMediaPauseOutcome.Code);
    }

    [TestMethod]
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

        Assert.IsTrue(summary.MonitoringReady);
        Assert.AreEqual(ProtectionStatusKind.ReviewPermissions, summary.ProtectionStatus);
    }

    [TestMethod]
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

        Assert.IsFalse(summary.MonitoringReady);
        Assert.IsFalse(summary.MonitoringFresh);
        Assert.AreEqual(ProtectionStatusKind.ServiceNotRunning, summary.ProtectionStatus);
    }

    [TestMethod]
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

        Assert.IsTrue(summary.MonitoringReady);
        Assert.AreEqual(ProtectionStatusKind.LockUnsupported, summary.ProtectionStatus);
    }

    [TestMethod]
    public void TimeoutValidationRejectsOutOfRangeValues()
    {
        Assert.IsFalse(IdleLockSettings.ValidateTimeoutMinutes(0).IsValid);
        Assert.IsFalse(IdleLockSettings.ValidateTimeoutMinutes(IdleLockSettings.MaximumTimeoutMinutes + 1).IsValid);
        Assert.IsTrue(IdleLockSettings.ValidateTimeoutMinutes(IdleLockSettings.MinimumTimeoutMinutes).IsValid);
    }

    [TestMethod]
    public void IdlePolicyWaitsUntilTimeout()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };
        var evaluation = IdleLockPolicy.Evaluate(settings, true, true, 240_000, 0);

        Assert.IsFalse(evaluation.ShouldLock);
        Assert.AreEqual(LockDecisionReason.TimeoutNotElapsed, evaluation.Reason);
    }

    [TestMethod]
    public void IdlePolicyLocksWhenTimeoutElapses()
    {
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };
        var evaluation = IdleLockPolicy.Evaluate(settings, true, true, 300_000, 0);

        Assert.IsTrue(evaluation.ShouldLock);
        Assert.AreEqual(LockDecisionReason.ReadyToLock, evaluation.Reason);
    }

    [TestMethod]
    public void ActivityTrackerResetsTouchAndScreenState()
    {
        var tracker = new IdleActivityTracker();
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

        tracker.Start(0, screenOn: true);
        tracker.RecordTouch(30_000);
        Assert.IsFalse(tracker.Evaluate(settings, true, 70_000).ShouldLock);

        tracker.SetScreenState(screenOn: false, 120_000);
        var screenOffEvaluation = tracker.Evaluate(settings, true, 300_000);
        Assert.IsFalse(screenOffEvaluation.ShouldLock);
        Assert.AreEqual(LockDecisionReason.ScreenOff, screenOffEvaluation.Reason);

        tracker.SetScreenState(screenOn: true, 300_000);
        Assert.IsFalse(tracker.Evaluate(settings, true, 330_000).ShouldLock);
    }

    [TestMethod]
    public void ActivityTrackerDoesNotLockDuringActiveTouchInteraction()
    {
        var tracker = new IdleActivityTracker();
        var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

        tracker.Start(0, screenOn: true);
        tracker.BeginInteraction(10_000);

        var activeInteractionEvaluation = tracker.Evaluate(settings, true, 120_000);
        Assert.IsFalse(activeInteractionEvaluation.ShouldLock);
        Assert.AreEqual(LockDecisionReason.InteractionInProgress, activeInteractionEvaluation.Reason);

        tracker.EndInteraction(120_000);
        Assert.IsFalse(tracker.Evaluate(settings, true, 150_000).ShouldLock);
        Assert.IsTrue(tracker.Evaluate(settings, true, 180_000).ShouldLock);
    }

    [TestMethod]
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

        Assert.AreEqual(IdleLockMonitoringAction.RecordScreenAlreadyOff, plan.Action);
        Assert.IsNull(plan.NextEvaluationDelayMilliseconds);
    }

    [TestMethod]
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

        Assert.AreEqual(IdleLockMonitoringAction.None, plan.Action);
        Assert.AreEqual(30_000, plan.NextEvaluationDelayMilliseconds);
    }

    [TestMethod]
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

        Assert.AreEqual(IdleLockMonitoringAction.LockScreen, plan.Action);
        Assert.AreEqual(0, plan.NextEvaluationDelayMilliseconds);
        Assert.AreEqual(LockOutcomeCode.ActionSent, IdleLockMonitoringPlanner.CreateLockOutcome(plan.Evaluation, true).Code);
        Assert.AreEqual(
            LockOutcomeCode.ActionFailedOrUnsupported,
            IdleLockMonitoringPlanner.CreateLockOutcome(plan.Evaluation, false).Code);
    }

    [TestMethod]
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

        Assert.AreEqual(10, loaded.TimeoutMinutes);
        AssertSequence(["com.video.app", "org.example.player"], loaded.MediaAppBlockList);
    }

    [TestMethod]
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

        Assert.AreEqual(MediaPausePlanKind.NoEligiblePlayback, plan.Kind);
        Assert.AreEqual(0, plan.EligibleSessions.Count);
    }

    [TestMethod]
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

        Assert.AreEqual(MediaPausePlanKind.PauseEligiblePlayback, plan.Kind);
        Assert.AreEqual(1, plan.EligibleSessions.Count);
        Assert.AreEqual("com.video.app", plan.EligibleSessions[0].PackageName);
    }

    [TestMethod]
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

        Assert.AreEqual(MediaPausePlanKind.PauseEligiblePlayback, plan.Kind);
        Assert.AreEqual(2, plan.EligibleSessions.Count);
        Assert.AreEqual("com.video.app", plan.EligibleSessions[0].PackageName);
        Assert.AreEqual("com.audio.app", plan.EligibleSessions[1].PackageName);
    }

    [TestMethod]
    public void MediaPlannerRequiresMediaAccess()
    {
        var plan = MediaPausePlanner.Plan(
            IdleLockSettings.Defaults with { MediaPauseEnabled = true },
            mediaAccessGranted: false,
            [new MediaSessionSnapshot("com.video.app", IsPlaying: true)]);

        Assert.AreEqual(MediaPausePlanKind.MissingPermission, plan.Kind);
        Assert.AreEqual(0, plan.EligibleSessions.Count);
    }

    private static void AssertSequence<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        CollectionAssert.AreEqual(expected.ToArray(), actual.ToArray());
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
