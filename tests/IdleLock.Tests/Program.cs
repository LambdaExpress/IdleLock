using IdleLock.Core.Idle;
using IdleLock.Core.Media;
using IdleLock.Core.Settings;

var tests = new (string Name, Action Body)[]
{
    ("defaults require explicit opt-in", DefaultsRequireExplicitOptIn),
    ("timeout validation rejects out-of-range values", TimeoutValidationRejectsInvalidValues),
    ("idle policy waits until timeout", IdlePolicyWaitsUntilTimeout),
    ("idle policy locks when timeout elapses", IdlePolicyLocksWhenTimeoutElapses),
    ("activity tracker resets touch and screen state", ActivityTrackerResetsTouchAndScreenState),
    ("settings store round-trips normalized allowlist", SettingsStoreRoundTripsAllowList),
    ("media planner skips audio-only playback", MediaPlannerSkipsAudioOnlyPlayback),
    ("media planner selects allowlisted playing session", MediaPlannerSelectsAllowlistedPlayingSession),
    ("media planner requires media access", MediaPlannerRequiresAccess)
};

var failed = 0;
foreach (var (name, body) in tests)
{
    try
    {
        body();
        Console.WriteLine($"[PASS] {name}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"[FAIL] {name}: {ex.Message}");
    }
}

return failed == 0 ? 0 : 1;

static void TimeoutValidationRejectsInvalidValues()
{
    AssertFalse(IdleLockSettings.ValidateTimeoutMinutes(0).IsValid);
    AssertFalse(IdleLockSettings.ValidateTimeoutMinutes(IdleLockSettings.MaximumTimeoutMinutes + 1).IsValid);
    AssertTrue(IdleLockSettings.ValidateTimeoutMinutes(IdleLockSettings.MinimumTimeoutMinutes).IsValid);
}

static void DefaultsRequireExplicitOptIn()
{
    AssertFalse(IdleLockSettings.Defaults.PermissionDisclosureAccepted);
    AssertFalse(IdleLockSettings.Defaults.IdleLockEnabled);
    AssertFalse(IdleLockSettings.Defaults.MediaPauseEnabled);
}

static void IdlePolicyWaitsUntilTimeout()
{
    var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };
    var evaluation = IdleLockPolicy.Evaluate(settings, true, true, 240_000, 0);
    AssertFalse(evaluation.ShouldLock);
    AssertEqual(LockDecisionReason.TimeoutNotElapsed, evaluation.Reason);
}

static void IdlePolicyLocksWhenTimeoutElapses()
{
    var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 5 };
    var evaluation = IdleLockPolicy.Evaluate(settings, true, true, 300_000, 0);
    AssertTrue(evaluation.ShouldLock);
    AssertEqual(LockDecisionReason.ReadyToLock, evaluation.Reason);
}

static void ActivityTrackerResetsTouchAndScreenState()
{
    var tracker = new IdleActivityTracker();
    var settings = IdleLockSettings.Defaults with { IdleLockEnabled = true, TimeoutMinutes = 1 };

    tracker.Start(0, screenOn: true);
    tracker.RecordTouch(30_000);
    AssertFalse(tracker.Evaluate(settings, true, 70_000).ShouldLock);

    tracker.SetScreenState(screenOn: false, 120_000);
    var screenOffEvaluation = tracker.Evaluate(settings, true, 300_000);
    AssertFalse(screenOffEvaluation.ShouldLock);
    AssertEqual(LockDecisionReason.ScreenOff, screenOffEvaluation.Reason);

    tracker.SetScreenState(screenOn: true, 300_000);
    AssertFalse(tracker.Evaluate(settings, true, 330_000).ShouldLock);
}

static void SettingsStoreRoundTripsAllowList()
{
    var store = new MemorySettingsStore();
    var settings = IdleLockSettings.Defaults with
    {
        TimeoutMinutes = 10,
        MediaPauseEnabled = true,
        VideoAppAllowList = AllowListParser.Parse("com.video.app, COM.VIDEO.APP; org.example.player")
    };

    store.Save(settings);
    var loaded = store.Load();

    AssertEqual(10, loaded.TimeoutMinutes);
    AssertSequence(["com.video.app", "org.example.player"], loaded.VideoAppAllowList);
}

static void MediaPlannerSkipsAudioOnlyPlayback()
{
    var settings = IdleLockSettings.Defaults with
    {
        MediaPauseEnabled = true,
        VideoAppAllowList = AllowListParser.Parse("com.video.app")
    };

    var plan = MediaPausePlanner.Plan(
        settings,
        mediaAccessGranted: true,
        [new MediaSessionSnapshot("com.audio.app", IsPlaying: true)]);

    AssertEqual(MediaPausePlanKind.NoEligiblePlayback, plan.Kind);
    AssertEqual(0, plan.EligibleSessions.Count);
}

static void MediaPlannerSelectsAllowlistedPlayingSession()
{
    var settings = IdleLockSettings.Defaults with
    {
        MediaPauseEnabled = true,
        VideoAppAllowList = AllowListParser.Parse("com.video.app")
    };

    var plan = MediaPausePlanner.Plan(
        settings,
        mediaAccessGranted: true,
        [
            new MediaSessionSnapshot("com.video.app", IsPlaying: true),
            new MediaSessionSnapshot("com.video.app", IsPlaying: false),
            new MediaSessionSnapshot("com.audio.app", IsPlaying: true)
        ]);

    AssertEqual(MediaPausePlanKind.PauseEligiblePlayback, plan.Kind);
    AssertEqual(1, plan.EligibleSessions.Count);
    AssertEqual("com.video.app", plan.EligibleSessions[0].PackageName);
}

static void MediaPlannerRequiresAccess()
{
    var plan = MediaPausePlanner.Plan(
        IdleLockSettings.Defaults with { MediaPauseEnabled = true },
        mediaAccessGranted: false,
        [new MediaSessionSnapshot("com.video.app", IsPlaying: true, MetadataIndicatesVideo: true)]);

    AssertEqual(MediaPausePlanKind.MissingPermission, plan.Kind);
    AssertEqual(0, plan.EligibleSessions.Count);
}

static void AssertTrue(bool condition)
{
    if (!condition)
    {
        throw new InvalidOperationException("Expected true.");
    }
}

static void AssertFalse(bool condition)
{
    if (condition)
    {
        throw new InvalidOperationException("Expected false.");
    }
}

static void AssertEqual<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }
}

static void AssertSequence<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
{
    AssertEqual(expected.Count, actual.Count);
    for (var i = 0; i < expected.Count; i++)
    {
        AssertEqual(expected[i], actual[i]);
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
            VideoAppAllowList = AllowListParser.Parse(AllowListParser.Serialize(settings.VideoAppAllowList))
        };
    }
}
