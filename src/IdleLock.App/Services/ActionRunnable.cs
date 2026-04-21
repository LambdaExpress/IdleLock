namespace IdleLock.App.Services;

internal sealed class ActionRunnable : Java.Lang.Object, Java.Lang.IRunnable
{
    private readonly Action _action;

    public ActionRunnable(Action action)
    {
        _action = action;
    }

    public void Run()
    {
        _action();
    }
}
