using Android.App;
using Android.Service.Notification;
using IdleLock.App.Infrastructure;

namespace IdleLock.App.Services;

[Service(
    Name = AndroidPermissionStatus.NotificationListenerClassName,
    Label = "@string/notification_listener_label",
    Permission = "android.permission.BIND_NOTIFICATION_LISTENER_SERVICE",
    Exported = true)]
[IntentFilter(["android.service.notification.NotificationListenerService"])]
public sealed class IdleLockNotificationListenerService : NotificationListenerService
{
    public override void OnListenerConnected()
    {
        base.OnListenerConnected();
        new AndroidDiagnosticsStore(this).RecordMediaPauseOutcome("Notification listener connected.");
    }

    public override void OnListenerDisconnected()
    {
        base.OnListenerDisconnected();
        new AndroidDiagnosticsStore(this).RecordMediaPauseOutcome("Notification listener disconnected.");
    }
}
