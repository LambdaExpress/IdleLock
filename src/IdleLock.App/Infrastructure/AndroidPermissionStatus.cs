using Android.Content;
using Android.Provider;

namespace IdleLock.App.Infrastructure;

public static class AndroidPermissionStatus
{
    public const string AccessibilityServiceName = "idlelock.app.IdleLockAccessibilityService";
    public const string NotificationListenerServiceName = "idlelock.app.IdleLockNotificationListenerService";

    private const string EnabledNotificationListenersKey = "enabled_notification_listeners";

    public static ComponentName CreateAccessibilityComponent(Context context)
    {
        return CreateComponent(context, AccessibilityServiceName);
    }

    public static ComponentName CreateNotificationListenerComponent(Context context)
    {
        return CreateComponent(context, NotificationListenerServiceName);
    }

    public static bool IsAccessibilityServiceEnabled(Context context)
    {
        var enabledServices = Settings.Secure.GetString(
            context.ContentResolver,
            Settings.Secure.EnabledAccessibilityServices);

        return ContainsComponent(enabledServices, CreateAccessibilityComponent(context));
    }

    public static bool IsNotificationListenerEnabled(Context context)
    {
        var enabledListeners = Settings.Secure.GetString(
            context.ContentResolver,
            EnabledNotificationListenersKey);

        return ContainsComponent(enabledListeners, CreateNotificationListenerComponent(context));
    }

    public static Intent CreateAccessibilitySettingsIntent()
    {
        return new Intent(Settings.ActionAccessibilitySettings).AddFlags(ActivityFlags.NewTask);
    }

    public static Intent CreateNotificationListenerSettingsIntent()
    {
        return new Intent(Settings.ActionNotificationListenerSettings).AddFlags(ActivityFlags.NewTask);
    }

    private static ComponentName CreateComponent(Context context, string serviceName)
    {
        var packageName = context.PackageName ?? context.ApplicationContext?.PackageName;
        if (string.IsNullOrWhiteSpace(packageName))
        {
            throw new InvalidOperationException("Android package name is unavailable.");
        }

        return new ComponentName(packageName, serviceName);
    }

    private static bool ContainsComponent(string? flattenedComponents, ComponentName target)
    {
        if (string.IsNullOrWhiteSpace(flattenedComponents))
        {
            return false;
        }

        var flattenedTarget = target.FlattenToString();
        var shortTarget = target.FlattenToShortString();
        return flattenedComponents
            .Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(component =>
                string.Equals(component, flattenedTarget, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(component, shortTarget, StringComparison.OrdinalIgnoreCase));
    }
}
