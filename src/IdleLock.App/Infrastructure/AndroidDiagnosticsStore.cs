using Android.Content;
using IdleLock.Core.Diagnostics;

namespace IdleLock.App.Infrastructure;

public sealed class AndroidDiagnosticsStore
{
    private const string PreferencesName = "idlelock.diagnostics";
    private const string LastTouchAtKey = "last_touch_at";
    private const string LastMonitoringHeartbeatAtKey = "last_monitoring_heartbeat_at";
    private const string LastLockAttemptAtKey = "last_lock_attempt_at";
    private const string LastLockOutcomeKey = "last_lock_outcome";
    private const string LastMediaPauseAtKey = "last_media_pause_at";
    private const string LastMediaPauseOutcomeKey = "last_media_pause_outcome";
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
            LastLockOutcome = preferences.GetString(LastLockOutcomeKey, "No lock attempt has run.")!,
            LastMediaPauseAt = ReadInstant(preferences, LastMediaPauseAtKey),
            LastMediaPauseOutcome = preferences.GetString(LastMediaPauseOutcomeKey, "No media pause decision has run.")!,
            TouchEventCount = preferences.GetLong(TouchEventCountKey, 0),
            MonitoringActive = preferences.GetBoolean(MonitoringActiveKey, false),
            ScreenOn = preferences.GetBoolean(ScreenOnKey, true)
        };
    }

    public void RecordTouch(bool screenOn)
    {
        var preferences = Preferences;
        var count = preferences.GetLong(TouchEventCountKey, 0) + 1;
        var editor = preferences.Edit()!;
        editor.PutLong(LastTouchAtKey, Now());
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

    public void RecordLockOutcome(string outcome)
    {
        var editor = Preferences.Edit()!;
        editor.PutLong(LastLockAttemptAtKey, Now());
        editor.PutString(LastLockOutcomeKey, outcome);
        editor.Apply();
    }

    public void RecordMediaPauseOutcome(string outcome)
    {
        var editor = Preferences.Edit()!;
        editor.PutLong(LastMediaPauseAtKey, Now());
        editor.PutString(LastMediaPauseOutcomeKey, outcome);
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
}
