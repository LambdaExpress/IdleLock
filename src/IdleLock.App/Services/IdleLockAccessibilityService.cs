using Android.AccessibilityServices;
using Android.App;
using Android.Content;
using Android.OS;
using Android.Views.Accessibility;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Diagnostics;
using IdleLock.Core.Idle;
using IdleLock.Core.Settings;

namespace IdleLock.App.Services;

[Service(
    Name = AndroidPermissionStatus.AccessibilityServiceName,
    Label = "@string/accessibility_service_label",
    Permission = "android.permission.BIND_ACCESSIBILITY_SERVICE",
    Exported = true)]
[IntentFilter(["android.accessibilityservice.AccessibilityService"])]
[MetaData("android.accessibilityservice", Resource = "@xml/accessibility_service_config")]
public sealed class IdleLockAccessibilityService : AccessibilityService
{
    private const long MaxEvaluationDelayMilliseconds = 30_000;
    private const long DiagnosticsTouchFlushIntervalMilliseconds = 10_000;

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
    private ActionRunnable? _touchDiagnosticsFlushRunnable;
    private ScreenStateReceiver? _screenStateReceiver;
    private readonly IdleActivityTracker _activityTracker = new();
    private long _lastTouchDiagnosticsFlushElapsedMilliseconds;
    private long _pendingTouchEventCount;
    private long _pendingLastTouchAtUnixMilliseconds;
    private bool _pendingTouchScreenOn = true;

    protected override void OnServiceConnected()
    {
        base.OnServiceConnected();

        _settingsStore = new AndroidIdleLockSettingsStore(this);
        _diagnosticsStore = new AndroidDiagnosticsStore(this);
        _mediaPauseController = new AndroidMediaPauseController(this, _diagnosticsStore);
        _handler = new Handler(Looper.MainLooper!);
        _evaluateRunnable = new ActionRunnable(EvaluateIdleState);
        _touchDiagnosticsFlushRunnable = new ActionRunnable(FlushPendingTouchDiagnostics);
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
            var now = SystemClock.ElapsedRealtime();
            if (HasEventType(e.EventType, EventTypes.TouchInteractionStart))
            {
                _activityTracker.BeginInteraction(now);
            }
            else if (HasEventType(e.EventType, EventTypes.TouchInteractionEnd))
            {
                _activityTracker.EndInteraction(now);
            }
            else
            {
                _activityTracker.RecordTouch(now);
            }

            QueueTouchDiagnostics(now, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), _activityTracker.ScreenOn);
            ScheduleNextEvaluation();
        }
    }

    public override void OnInterrupt()
    {
        _diagnosticsStore?.RecordMonitoring(false);
    }

    public override void OnDestroy()
    {
        FlushPendingTouchDiagnostics();
        if (_evaluateRunnable is not null)
        {
            _handler?.RemoveCallbacks(_evaluateRunnable);
        }
        if (_touchDiagnosticsFlushRunnable is not null)
        {
            _handler?.RemoveCallbacks(_touchDiagnosticsFlushRunnable);
        }
        if (_screenStateReceiver is not null)
        {
            UnregisterReceiver(_screenStateReceiver);
            _screenStateReceiver = null;
        }

        _diagnosticsStore?.RecordMonitoring(false);
        base.OnDestroy();
    }

    private void QueueTouchDiagnostics(long nowElapsedMilliseconds, long lastTouchAtUnixMilliseconds, bool screenOn)
    {
        if (_handler is null || _touchDiagnosticsFlushRunnable is null)
        {
            return;
        }

        _pendingTouchEventCount++;
        _pendingLastTouchAtUnixMilliseconds = lastTouchAtUnixMilliseconds;
        _pendingTouchScreenOn = screenOn;

        if (_lastTouchDiagnosticsFlushElapsedMilliseconds == 0 ||
            nowElapsedMilliseconds - _lastTouchDiagnosticsFlushElapsedMilliseconds >= DiagnosticsTouchFlushIntervalMilliseconds)
        {
            FlushPendingTouchDiagnostics(nowElapsedMilliseconds);
            return;
        }

        var delay = Math.Max(
            1_000,
            DiagnosticsTouchFlushIntervalMilliseconds - (nowElapsedMilliseconds - _lastTouchDiagnosticsFlushElapsedMilliseconds));
        _handler.RemoveCallbacks(_touchDiagnosticsFlushRunnable);
        _handler.PostDelayed(_touchDiagnosticsFlushRunnable, delay);
    }

    private void FlushPendingTouchDiagnostics()
    {
        FlushPendingTouchDiagnostics(SystemClock.ElapsedRealtime());
    }

    private void FlushPendingTouchDiagnostics(long nowElapsedMilliseconds)
    {
        if (_diagnosticsStore is null || _pendingTouchEventCount <= 0)
        {
            return;
        }

        _diagnosticsStore.RecordTouch(_pendingTouchScreenOn, _pendingTouchEventCount, _pendingLastTouchAtUnixMilliseconds);
        _diagnosticsStore.RecordMonitoringHeartbeat(_pendingTouchScreenOn);
        _lastTouchDiagnosticsFlushElapsedMilliseconds = nowElapsedMilliseconds;
        _pendingTouchEventCount = 0;
        _pendingLastTouchAtUnixMilliseconds = 0;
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
        FlushPendingTouchDiagnostics();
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
            if (_touchDiagnosticsFlushRunnable is not null)
            {
                _handler?.RemoveCallbacks(_touchDiagnosticsFlushRunnable);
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
        var plan = CreateMonitoringPlan(settings, SystemClock.ElapsedRealtime());
        if (!plan.NextEvaluationDelayMilliseconds.HasValue)
        {
            return;
        }

        _handler.PostDelayed(_evaluateRunnable, plan.NextEvaluationDelayMilliseconds.Value);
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
        var plan = CreateMonitoringPlan(settings, now);

        if (plan.Action != IdleLockMonitoringAction.LockScreen)
        {
            if (plan.Action == IdleLockMonitoringAction.RecordScreenAlreadyOff)
            {
                _diagnosticsStore.RecordLockOutcome(LockOutcome.ScreenAlreadyOff);
            }

            ScheduleNextEvaluation();
            return;
        }

        _mediaPauseController?.PauseEligibleSessionsIfNeeded(settings);

        var locked = Build.VERSION.SdkInt >= BuildVersionCodes.P &&
            PerformGlobalAction(GlobalAction.LockScreen);

        _diagnosticsStore.RecordLockOutcome(IdleLockMonitoringPlanner.CreateLockOutcome(plan.Evaluation, locked));

        _activityTracker.RecordTouch(now);
        ScheduleNextEvaluation();
    }

    private IdleLockMonitoringPlan CreateMonitoringPlan(IdleLockSettings settings, long nowElapsedMilliseconds)
    {
        return IdleLockMonitoringPlanner.Plan(
            settings,
            accessibilityEnabled: true,
            _activityTracker.ScreenOn,
            _activityTracker.InteractionInProgress,
            nowElapsedMilliseconds,
            _activityTracker.LastTouchElapsedMilliseconds,
            MaxEvaluationDelayMilliseconds);
    }

    private bool ReadInitialScreenState()
    {
        var powerManager = GetSystemService(PowerService) as PowerManager;
        return powerManager?.IsInteractive ?? true;
    }

    private static bool IsUserActivityEvent(EventTypes eventType)
    {
        return HasEventType(UserActivityEventTypes, eventType);
    }

    private static bool HasEventType(EventTypes eventTypes, EventTypes eventType)
    {
        return (eventTypes & eventType) != 0;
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
