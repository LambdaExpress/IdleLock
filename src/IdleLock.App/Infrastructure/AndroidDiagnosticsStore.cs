using Android.Content;
using IdleLock.Core.Diagnostics;

namespace IdleLock.App.Infrastructure;

public sealed class AndroidDiagnosticsStore : IIdleLockDiagnosticsStore
{
    private const string PreferencesName = "idlelock.diagnostics";
    private const string LastTouchAtKey = "last_touch_at";
    private const string LastMonitoringHeartbeatAtKey = "last_monitoring_heartbeat_at";
    private const string LastLockAttemptAtKey = "last_lock_attempt_at";
    private const string LegacyLastLockOutcomeKey = "last_lock_outcome";
    private const string LastLockOutcomeCodeKey = "last_lock_outcome_code";
    private const string LastLockOutcomeDetailKey = "last_lock_outcome_detail";
    private const string LastMediaPauseAtKey = "last_media_pause_at";
    private const string LegacyLastMediaPauseOutcomeKey = "last_media_pause_outcome";
    private const string LastMediaPauseOutcomeCodeKey = "last_media_pause_outcome_code";
    private const string LastMediaPauseOutcomeDetailKey = "last_media_pause_outcome_detail";
    private const string TouchEventCountKey = "touch_event_count";
    private const string MonitoringActiveKey = "monitoring_active";
    private const string ScreenOnKey = "screen_on";

    private readonly Context _context;

    public AndroidDiagnosticsStore(Context context)
    {
        _context = context.ApplicationContext ?? context;
    }

    public IdleLockDiagnostics Load()
    {
        var preferences = Preferences;
        return new IdleLockDiagnostics
        {
            LastTouchAt = ReadInstant(preferences, LastTouchAtKey),
            LastMonitoringHeartbeatAt = ReadInstant(preferences, LastMonitoringHeartbeatAtKey),
            LastLockAttemptAt = ReadInstant(preferences, LastLockAttemptAtKey),
            LastLockOutcome = ReadLockOutcome(preferences),
            LastMediaPauseAt = ReadInstant(preferences, LastMediaPauseAtKey),
            LastMediaPauseOutcome = ReadMediaPauseOutcome(preferences),
            TouchEventCount = preferences.GetLong(TouchEventCountKey, 0),
            MonitoringActive = preferences.GetBoolean(MonitoringActiveKey, false),
            ScreenOn = preferences.GetBoolean(ScreenOnKey, true)
        };
    }

    public void RecordTouch(bool screenOn, long touchEventCountDelta = 1, long? lastTouchAtUnixMilliseconds = null)
    {
        var preferences = Preferences;
        var count = preferences.GetLong(TouchEventCountKey, 0) + Math.Max(0, touchEventCountDelta);
        var editor = preferences.Edit()!;
        editor.PutLong(LastTouchAtKey, lastTouchAtUnixMilliseconds ?? Now());
        editor.PutLong(TouchEventCountKey, count);
        editor.PutBoolean(ScreenOnKey, screenOn);
        editor.Apply();
    }

    public void RecordMonitoring(bool active)
    {
        var editor = Preferences.Edit()!;
        editor.PutBoolean(MonitoringActiveKey, active);
        if (active)
        {
            editor.PutLong(LastMonitoringHeartbeatAtKey, Now());
        }

        editor.Apply();
    }

    public void RecordMonitoringHeartbeat(bool screenOn)
    {
        var editor = Preferences.Edit()!;
        editor.PutBoolean(MonitoringActiveKey, true);
        editor.PutBoolean(ScreenOnKey, screenOn);
        editor.PutLong(LastMonitoringHeartbeatAtKey, Now());
        editor.Apply();
    }

    public void RecordScreenState(bool screenOn)
    {
        var editor = Preferences.Edit()!;
        editor.PutBoolean(ScreenOnKey, screenOn);
        editor.Apply();
    }

    public void RecordLockOutcome(LockOutcome outcome)
    {
        var editor = Preferences.Edit()!;
        editor.PutLong(LastLockAttemptAtKey, Now());
        editor.PutString(LastLockOutcomeCodeKey, outcome.Code.ToString());
        PutOptionalString(editor, LastLockOutcomeDetailKey, outcome.Detail);
        editor.Apply();
    }

    public void RecordMediaPauseOutcome(MediaPauseOutcome outcome)
    {
        var editor = Preferences.Edit()!;
        editor.PutLong(LastMediaPauseAtKey, Now());
        editor.PutString(LastMediaPauseOutcomeCodeKey, outcome.Code.ToString());
        PutOptionalString(editor, LastMediaPauseOutcomeDetailKey, outcome.Detail);
        editor.Apply();
    }

    private ISharedPreferences Preferences =>
        _context.GetSharedPreferences(PreferencesName, FileCreationMode.Private)!;

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    private static DateTimeOffset? ReadInstant(ISharedPreferences preferences, string key)
    {
        var value = preferences.GetLong(key, 0);
        return value <= 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(value);
    }

    private static LockOutcome ReadLockOutcome(ISharedPreferences preferences)
    {
        var codeValue = preferences.GetString(LastLockOutcomeCodeKey, null);
        if (!string.IsNullOrWhiteSpace(codeValue) &&
            Enum.TryParse<LockOutcomeCode>(codeValue, ignoreCase: true, out var code))
        {
            return new LockOutcome(code, ReadOptionalString(preferences, LastLockOutcomeDetailKey));
        }

        return ReadLegacyLockOutcome(preferences.GetString(LegacyLastLockOutcomeKey, null));
    }

    private static LockOutcome ReadLegacyLockOutcome(string? outcome)
    {
        return outcome switch
        {
            "Skipped because the screen is already off." => LockOutcome.ScreenAlreadyOff,
            "Lock action failed or is unsupported on this device." => LockOutcome.ActionFailedOrUnsupported,
            not null when outcome.StartsWith("Lock action sent after ", StringComparison.Ordinal) =>
                new LockOutcome(LockOutcomeCode.ActionSent),
            _ => LockOutcome.NoAttempt
        };
    }

    private static MediaPauseOutcome ReadMediaPauseOutcome(ISharedPreferences preferences)
    {
        var codeValue = preferences.GetString(LastMediaPauseOutcomeCodeKey, null);
        if (!string.IsNullOrWhiteSpace(codeValue) &&
            Enum.TryParse<MediaPauseOutcomeCode>(codeValue, ignoreCase: true, out var code))
        {
            return new MediaPauseOutcome(code, ReadOptionalString(preferences, LastMediaPauseOutcomeDetailKey));
        }

        return ReadLegacyMediaPauseOutcome(preferences.GetString(LegacyLastMediaPauseOutcomeKey, null));
    }

    private static MediaPauseOutcome ReadLegacyMediaPauseOutcome(string? outcome)
    {
        return outcome switch
        {
            "Skipped because media pause is disabled." or "No pause attempted: Disabled." => MediaPauseOutcome.Disabled,
            "Skipped because notification listener access is not granted." or "No pause attempted: MissingPermission." =>
                MediaPauseOutcome.MissingPermission,
            "Skipped because MediaSessionManager is unavailable." => MediaPauseOutcome.ManagerUnavailable,
            "No pause attempted: NoEligiblePlayback." => MediaPauseOutcome.NoEligiblePlayback,
            "Notification listener connected." => MediaPauseOutcome.ListenerConnected,
            "Notification listener disconnected." => MediaPauseOutcome.ListenerDisconnected,
            not null when outcome.StartsWith("Skipped because active media sessions could not be read:", StringComparison.Ordinal) =>
                new MediaPauseOutcome(MediaPauseOutcomeCode.SessionsUnavailable),
            not null when outcome.StartsWith("Pause attempted for ", StringComparison.Ordinal) =>
                new MediaPauseOutcome(MediaPauseOutcomeCode.PauseAttempted),
            _ => MediaPauseOutcome.NoDecision
        };
    }

    private static string? ReadOptionalString(ISharedPreferences preferences, string key)
    {
        var value = preferences.GetString(key, null);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static void PutOptionalString(ISharedPreferencesEditor editor, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            editor.Remove(key);
            return;
        }

        editor.PutString(key, value);
    }
}
