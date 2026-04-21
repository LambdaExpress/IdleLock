using Android.OS;

namespace IdleLock.App.Services;

internal sealed class DiagnosticsRefreshScheduler
{
    private readonly Handler _handler;
    private readonly ActionRunnable _runnable;
    private readonly Action _refresh;
    private readonly long _intervalMilliseconds;
    private bool _active;

    public DiagnosticsRefreshScheduler(long intervalMilliseconds, Action refresh)
    {
        _intervalMilliseconds = intervalMilliseconds;
        _refresh = refresh;
        _handler = new Handler(Looper.MainLooper!);
        _runnable = new ActionRunnable(RefreshAndScheduleNext);
    }

    public void Start()
    {
        _active = true;
        ScheduleNext();
    }

    public void Stop()
    {
        _active = false;
        _handler.RemoveCallbacks(_runnable);
    }

    private void RefreshAndScheduleNext()
    {
        if (!_active)
        {
            return;
        }

        _refresh();
        ScheduleNext();
    }

    private void ScheduleNext()
    {
        if (!_active)
        {
            return;
        }

        _handler.RemoveCallbacks(_runnable);
        _handler.PostDelayed(_runnable, _intervalMilliseconds);
    }
}
