using IdleLock.Core.Settings;

namespace IdleLock.Core.Idle;

public sealed class IdleActivityTracker
{
    public long LastTouchElapsedMilliseconds { get; private set; }
    public bool ScreenOn { get; private set; } = true;

    public void Start(long nowElapsedMilliseconds, bool screenOn)
    {
        LastTouchElapsedMilliseconds = nowElapsedMilliseconds;
        ScreenOn = screenOn;
    }

    public void RecordTouch(long nowElapsedMilliseconds)
    {
        LastTouchElapsedMilliseconds = nowElapsedMilliseconds;
    }

    public void SetScreenState(bool screenOn, long nowElapsedMilliseconds)
    {
        ScreenOn = screenOn;
        if (screenOn)
        {
            LastTouchElapsedMilliseconds = nowElapsedMilliseconds;
        }
    }

    public LockEvaluation Evaluate(IdleLockSettings settings, bool accessibilityEnabled, long nowElapsedMilliseconds)
    {
        return IdleLockPolicy.Evaluate(
            settings,
            accessibilityEnabled,
            ScreenOn,
            nowElapsedMilliseconds,
            LastTouchElapsedMilliseconds);
    }
}
