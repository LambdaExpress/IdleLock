using Android.Content;
using Android.Provider;

namespace IdleLock.App.Infrastructure;

public static class AndroidPermissionStatus
{
    public const string PackageName = "com.idlelock.app";
    public const string AccessibilityServiceClassName = PackageName + ".IdleLockAccessibilityService";
    public const string NotificationListenerClassName = PackageName + ".IdleLockNotificationListenerService";

    private const string EnabledNotificationListenersKey = "enabled_notification_listeners";

    public static ComponentName AccessibilityComponent { get; } =
        new(PackageName, AccessibilityServiceClassName);

    public static ComponentName NotificationListenerComponent { get; } =
        new(PackageName, NotificationListenerClassName);

    public static bool IsAccessibilityServiceEnabled(Context context)
    {
        var enabledServices = Settings.Secure.GetString(
            context.ContentResolver,
            Settings.Secure.EnabledAccessibilityServices);

        return ContainsComponent(enabledServices, AccessibilityComponent);
    }

    public static bool IsNotificationListenerEnabled(Context context)
    {
        var enabledListeners = Settings.Secure.GetString(
            context.ContentResolver,
            EnabledNotificationListenersKey);

        return ContainsComponent(enabledListeners, NotificationListenerComponent);
    }

    public static Intent CreateAccessibilitySettingsIntent()
    {
        return new Intent(Settings.ActionAccessibilitySettings).AddFlags(ActivityFlags.NewTask);
    }

    public static Intent CreateNotificationListenerSettingsIntent()
    {
        return new Intent(Settings.ActionNotificationListenerSettings).AddFlags(ActivityFlags.NewTask);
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
