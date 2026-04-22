using Android.Content;
using IdleLock.App.Presentation;

namespace IdleLock.App.Infrastructure;

internal sealed class AndroidTextProvider : ITextProvider
{
    private readonly Context _context;

    public AndroidTextProvider(Context context)
    {
        _context = context.ApplicationContext ?? context;
    }

    public string Get(string key)
    {
        var resourceId = _context.Resources?.GetIdentifier(key, "string", _context.PackageName) ?? 0;
        return resourceId == 0 ? key : _context.GetString(resourceId) ?? key;
    }

    public string Format(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }
}
