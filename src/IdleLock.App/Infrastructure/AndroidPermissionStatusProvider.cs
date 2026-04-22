using Android.Content;
using IdleLock.App.Presentation;

namespace IdleLock.App.Infrastructure;

internal sealed class AndroidPermissionStatusProvider : IPermissionStatusProvider
{
    private readonly Context _context;

    public AndroidPermissionStatusProvider(Context context)
    {
        _context = context.ApplicationContext ?? context;
    }

    public bool AccessibilityEnabled => AndroidPermissionStatus.IsAccessibilityServiceEnabled(_context);

    public bool MediaAccessEnabled => AndroidPermissionStatus.IsNotificationListenerEnabled(_context);
}
