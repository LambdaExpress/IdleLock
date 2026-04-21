using Android.AccessibilityServices;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Views.Accessibility;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Idle;

namespace IdleLock.App.Services;

[Service(
    Name = AndroidPermissionStatus.AccessibilityServiceClassName,
    Label = "@string/accessibility_service_label",
    Permission = "android.permission.BIND_ACCESSIBILITY_SERVICE",
    Exported = true)]
[IntentFilter(["android.accessibilityservice.AccessibilityService"])]
[MetaData("android.accessibilityservice", Resource = "@xml/accessibility_service_config")]
public sealed class IdleLockAccessibilityService : AccessibilityService
{
    private const long MaxEvaluationDelayMilliseconds = 30_000;

    private const EventTypes UserActivityEventTypes =
        EventTypes.TouchInteractionStart |
        EventTypes.TouchInteractionEnd |
        EventTypes.ViewClicked |
        EventTypes.ViewLongClicked |
        EventTypes.ViewScrolled |
        EventTypes.ViewSelected |
        EventTypes.ViewTextChanged |
        EventTypes.ViewTextSelectionChanged;

    private AndroidIdleLockSettingsStore? _settingsStore;
    private AndroidDiagnosticsStore? _diagnosticsStore;
    private AndroidMediaPauseController? _mediaPauseController;
    private Handler? _handler;
    private ActionRunnable? _evaluateRunnable;
    private ScreenStateReceiver? _screenStateReceiver;
    private readonly IdleActivityTracker _activityTracker = new();

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();

        _settingsStore = new AndroidIdleLockSettingsStore(this);
        _diagnosticsStore = new AndroidDiagnosticsStore(this);
        _mediaPauseController = new AndroidMediaPauseController(this, _diagnosticsStore);
        _handler = new Handler(Looper.MainLooper!);
        _evaluateRunnable = new ActionRunnable(EvaluateIdleState);
        _activityTracker.Start(SystemClock.ElapsedRealtime(), ReadInitialScreenState());

        ConfigureServiceInfo();
        RegisterScreenReceiver();
        _diagnosticsStore.RecordMonitoring(true);
        _diagnosticsStore.RecordMonitoringHeartbeat(_activityTracker.ScreenOn);
        ScheduleNextEvaluation();
    }

    public override void OnAccessibilityEvent(AccessibilityEvent? e)
    {
        if (e is null)
        {
            return;
        }

        if (IsUserActivityEvent(e.EventType))
        {
            _activityTracker.RecordTouch(SystemClock.ElapsedRealtime());
            _diagnosticsStore?.RecordTouch(_activityTracker.ScreenOn);
            _diagnosticsStore?.RecordMonitoringHeartbeat(_activityTracker.ScreenOn);
            ScheduleNextEvaluation();
        }
    }

    public override void OnInterrupt()
    {
        _diagnosticsStore?.RecordMonitoring(false);
    }

    public override void OnDestroy()
    {
        if (_evaluateRunnable is not null)
        {
            _handler?.RemoveCallbacks(_evaluateRunnable);
        }
        if (_screenStateReceiver is not null)
        {
            UnregisterReceiver(_screenStateReceiver);
            _screenStateReceiver = null;
        }

        _diagnosticsStore?.RecordMonitoring(false);
        base.OnDestroy();
    }

    private void RegisterScreenReceiver()
    {
        _screenStateReceiver = new ScreenStateReceiver(OnScreenStateChanged);
        var filter = new IntentFilter();
        filter.AddAction(Intent.ActionScreenOn);
        filter.AddAction(Intent.ActionScreenOff);
        RegisterReceiver(_screenStateReceiver, filter);
    }

    private void OnScreenStateChanged(bool screenOn)
    {
        _activityTracker.SetScreenState(screenOn, SystemClock.ElapsedRealtime());
        _diagnosticsStore?.RecordScreenState(screenOn);
        _diagnosticsStore?.RecordMonitoringHeartbeat(screenOn);
        if (screenOn)
        {
            ScheduleNextEvaluation();
        }
        else
        {
            if (_evaluateRunnable is not null)
            {
                _handler?.RemoveCallbacks(_evaluateRunnable);
            }
        }
    }

    private void ScheduleNextEvaluation()
    {
        if (_handler is null || _evaluateRunnable is null || _settingsStore is null)
        {
            return;
        }

        _handler.RemoveCallbacks(_evaluateRunnable);

        var settings = _settingsStore.Load();
        var evaluation = _activityTracker.Evaluate(
            settings,
            accessibilityEnabled: true,
            nowElapsedMilliseconds: SystemClock.ElapsedRealtime());

        if (evaluation.Reason is LockDecisionReason.MonitoringDisabled or LockDecisionReason.InvalidTimeout or LockDecisionReason.ScreenOff)
        {
            return;
        }

        var delay = evaluation.ShouldLock
            ? 0
            : Math.Min(MaxEvaluationDelayMilliseconds, Math.Max(1_000, Convert.ToInt64(evaluation.Remaining.TotalMilliseconds)));

        _handler.PostDelayed(_evaluateRunnable, delay);
    }

    private void EvaluateIdleState()
    {
        if (_settingsStore is null || _diagnosticsStore is null)
        {
            return;
        }

        var now = SystemClock.ElapsedRealtime();
        var settings = _settingsStore.Load();
        _diagnosticsStore.RecordMonitoringHeartbeat(_activityTracker.ScreenOn);
        var evaluation = _activityTracker.Evaluate(
            settings,
            accessibilityEnabled: true,
            nowElapsedMilliseconds: now);

        if (!evaluation.ShouldLock)
        {
            if (evaluation.Reason == LockDecisionReason.ScreenOff)
            {
                _diagnosticsStore.RecordLockOutcome("Skipped because the screen is already off.");
            }

            ScheduleNextEvaluation();
            return;
        }

        _mediaPauseController?.PauseEligibleSessionsIfNeeded(settings);

        var locked = Build.VERSION.SdkInt >= BuildVersionCodes.P &&
            PerformGlobalAction(GlobalAction.LockScreen);

        _diagnosticsStore.RecordLockOutcome(locked
            ? $"Lock action sent after {evaluation.IdleDuration.TotalMinutes:F1} idle minute(s)."
            : "Lock action failed or is unsupported on this device.");

        _activityTracker.RecordTouch(now);
        ScheduleNextEvaluation();
    }

    private bool ReadInitialScreenState()
    {
        var powerManager = GetSystemService(PowerService) as PowerManager;
        return powerManager?.IsInteractive ?? true;
    }

    private static bool IsUserActivityEvent(EventTypes eventType)
    {
        return (UserActivityEventTypes & eventType) != 0;
    }

    private void ConfigureServiceInfo()
    {
        var serviceInfo = ServiceInfo;
        if (serviceInfo is null)
        {
            return;
        }

        serviceInfo.EventTypes = UserActivityEventTypes;
        serviceInfo.FeedbackType = FeedbackFlags.Generic;
        serviceInfo.Flags |= AccessibilityServiceFlags.IncludeNotImportantViews;
        serviceInfo.NotificationTimeout = 0;
        SetServiceInfo(serviceInfo);
    }
}
