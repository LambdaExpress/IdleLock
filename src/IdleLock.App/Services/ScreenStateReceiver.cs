using Android.Content;

namespace IdleLock.App.Services;

internal sealed class ScreenStateReceiver : BroadcastReceiver
{
    private readonly Action<bool> _onScreenStateChanged;

    public ScreenStateReceiver(Action<bool> onScreenStateChanged)
    {
        _onScreenStateChanged = onScreenStateChanged;
    }

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action == Intent.ActionScreenOn)
        {
            _onScreenStateChanged(true);
        }
        else if (intent?.Action == Intent.ActionScreenOff)
        {
            _onScreenStateChanged(false);
        }
    }
}
