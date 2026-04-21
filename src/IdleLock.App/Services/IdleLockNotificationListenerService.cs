using Android.App;
using Android.Service.Notification;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Diagnostics;

namespace IdleLock.App.Services;

[Service(
    Name = AndroidPermissionStatus.NotificationListenerServiceName,
    Label = "@string/notification_listener_label",
    Permission = "android.permission.BIND_NOTIFICATION_LISTENER_SERVICE",
    Exported = true)]
[IntentFilter(["android.service.notification.NotificationListenerService"])]
public sealed class IdleLockNotificationListenerService : NotificationListenerService
{
    public override void OnListenerConnected()
    {
        base.OnListenerConnected();
        new AndroidDiagnosticsStore(this).RecordMediaPauseOutcome(MediaPauseOutcome.ListenerConnected);
    }

    public override void OnListenerDisconnected()
    {
        base.OnListenerDisconnected();
        new AndroidDiagnosticsStore(this).RecordMediaPauseOutcome(MediaPauseOutcome.ListenerDisconnected);
    }
}
