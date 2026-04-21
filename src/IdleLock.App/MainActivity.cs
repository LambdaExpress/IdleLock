using Android.App;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Views;
using Android.Widget;
using IdleLock.App.Infrastructure;
using IdleLock.App.Services;

namespace IdleLock.App;

[Activity(Label = "IdleLock", MainLauncher = true, Exported = true)]
public sealed partial class MainActivity : Activity
{
    private const long DiagnosticsRefreshIntervalMilliseconds = 1_000;
    private const long MonitoringStaleAfterMilliseconds = 90_000;
    private const long PageTransitionOutMilliseconds = 90;
    private const long PageTransitionInMilliseconds = 180;
    private const float BottomNavTransitionScale = 0.98f;

    private enum MainPage
    {
        Status,
        Config,
        Logs
    }

    private sealed record AppDisplayInfo(string Label, Drawable? Icon);
    private sealed record MediaAppInfo(string PackageName, string Label, Drawable? Icon);

    private static readonly Color BackgroundColor = Color.Rgb(244, 251, 248);
    private static readonly Color SurfaceColor = Color.Rgb(255, 255, 255);
    private static readonly Color SurfaceContainerColor = Color.Rgb(232, 239, 236);
    private static readonly Color SurfaceContainerLowColor = Color.Rgb(238, 245, 242);
    private static readonly Color SurfaceContainerHighColor = Color.Rgb(227, 234, 231);
    private static readonly Color SurfaceVariantColor = Color.Rgb(221, 228, 225);
    private static readonly Color PrimaryColor = Color.Rgb(0, 81, 74);
    private static readonly Color PrimaryContainerColor = Color.Rgb(18, 107, 98);
    private static readonly Color OnPrimaryContainerColor = Color.Rgb(155, 233, 221);
    private static readonly Color SecondaryContainerColor = Color.Rgb(147, 189, 255);
    private static readonly Color OnSecondaryContainerColor = Color.Rgb(24, 76, 134);
    private static readonly Color ErrorColor = Color.Rgb(186, 26, 26);
    private static readonly Color TextColor = Color.Rgb(22, 29, 27);
    private static readonly Color MutedTextColor = Color.Rgb(63, 73, 71);
    private static readonly Color OutlineColor = Color.Rgb(111, 121, 119);

    private AndroidIdleLockSettingsStore? _settingsStore;
    private AndroidDiagnosticsStore? _diagnosticsStore;
    private FrameLayout? _contentHost;
    private LinearLayout? _bottomNav;
    private MainPage _selectedPage = MainPage.Config;
    private LinearLayout? _monitoringStatusPill;
    private View? _monitoringStatusDot;
    private TextView? _monitoringStatusText;
    private TextView? _disclosureStatusText;
    private TextView? _disclosureActionButton;
    private TextView? _accessibilityStatusText;
    private TextView? _accessibilityActionButton;
    private TextView? _mediaStatusText;
    private TextView? _mediaActionButton;
    private TextView? _monitoringValue;
    private TextView? _heartbeatValue;
    private TextView? _screenValue;
    private TextView? _lastTouchValue;
    private TextView? _touchCountValue;
    private TextView? _lastLockValue;
    private TextView? _lastMediaPauseValue;
    private FrameLayout? _idleLockToggleTrack;
    private View? _idleLockToggleKnob;
    private FrameLayout? _mediaPauseToggleTrack;
    private View? _mediaPauseToggleKnob;
    private EditText? _timeoutInput;
    private LinearLayout? _videoAppBlockListContainer;
    private TextView? _protectionTitle;
    private TextView? _protectionHelper;
    private TextView? _logLockTime;
    private TextView? _logLockDetail;
    private TextView? _logMediaTime;
    private TextView? _logMediaDetail;
    private TextView? _logTouchTime;
    private TextView? _logTouchDetail;
    private bool _permissionDisclosureAccepted;
    private bool _idleLockEnabled;
    private bool _mediaPauseEnabled;
    private IReadOnlyList<string> _videoAppBlockList = [];
    private bool _isApplyingSettingsToControls;
    private bool _isPageTransitionRunning;
    private Handler? _diagnosticsRefreshHandler;
    private ActionRunnable? _diagnosticsRefreshRunnable;
    private bool _diagnosticsRefreshActive;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        _settingsStore = new AndroidIdleLockSettingsStore(this);
        _diagnosticsStore = new AndroidDiagnosticsStore(this);
        _diagnosticsRefreshHandler = new Handler(Looper.MainLooper!);
        _diagnosticsRefreshRunnable = new ActionRunnable(RefreshDiagnosticsUiAndScheduleNext);

        SetContentView(BuildContentView());
        RefreshUi();
    }

    protected override void OnResume()
    {
        base.OnResume();
        _diagnosticsRefreshActive = true;
        RefreshUi();
        ScheduleDiagnosticsRefresh();
    }

    protected override void OnPause()
    {
        _diagnosticsRefreshActive = false;
        StopDiagnosticsRefresh();
        base.OnPause();
    }
}
