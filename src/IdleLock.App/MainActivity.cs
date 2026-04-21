using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Media.Session;
using Android.OS;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using IdleLock.App.Infrastructure;
using IdleLock.App.Services;
using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;

namespace IdleLock.App;

[Activity(Label = "IdleLock", MainLauncher = true, Exported = true)]
public sealed class MainActivity : Activity
{
    private const long DiagnosticsRefreshIntervalMilliseconds = 1_000;
    private const long MonitoringStaleAfterMilliseconds = 90_000;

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

    private View BuildContentView()
    {
        var frame = new FrameLayout(this);
        frame.SetBackgroundColor(BackgroundColor);

        _contentHost = new FrameLayout(this);
        frame.AddView(_contentHost, MatchFrameLayoutParams());
        AddTopAppBar(frame);
        AddBottomNav(frame);
        RenderSelectedPage();

        return frame;
    }

    private void RenderSelectedPage()
    {
        if (_contentHost is null)
        {
            return;
        }

        ResetContentReferences();
        _contentHost.RemoveAllViews();
        _contentHost.AddView(BuildScrollableContent(_selectedPage), MatchFrameLayoutParams());
        RenderBottomNav();
        RefreshUi();
    }

    private void ResetContentReferences()
    {
        _monitoringStatusPill = null;
        _monitoringStatusDot = null;
        _monitoringStatusText = null;
        _disclosureStatusText = null;
        _disclosureActionButton = null;
        _accessibilityStatusText = null;
        _accessibilityActionButton = null;
        _mediaStatusText = null;
        _mediaActionButton = null;
        _monitoringValue = null;
        _heartbeatValue = null;
        _screenValue = null;
        _lastTouchValue = null;
        _touchCountValue = null;
        _lastLockValue = null;
        _lastMediaPauseValue = null;
        _idleLockToggleTrack = null;
        _idleLockToggleKnob = null;
        _mediaPauseToggleTrack = null;
        _mediaPauseToggleKnob = null;
        _timeoutInput = null;
        _videoAppBlockListContainer = null;
        _protectionTitle = null;
        _protectionHelper = null;
        _logLockTime = null;
        _logLockDetail = null;
        _logMediaTime = null;
        _logMediaDetail = null;
        _logTouchTime = null;
        _logTouchDetail = null;
    }

    private ScrollView BuildScrollableContent(MainPage page)
    {
        var scrollView = new ScrollView(this)
        {
            FillViewport = true
        };
        scrollView.SetBackgroundColor(BackgroundColor);

        var content = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        content.SetPadding(Dp(16), Dp(104), Dp(16), Dp(100));

        scrollView.AddView(content, new ScrollView.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            ViewGroup.LayoutParams.WrapContent));

        switch (page)
        {
            case MainPage.Status:
                AddPageHeader(content, Resource.String.screen_status_title, Resource.String.screen_status_subtitle, showMonitoringPill: true);
                AddProtectionStatusPanel(content);
                AddReadinessPanel(content);
                break;
            case MainPage.Config:
                AddPageHeader(content, Resource.String.screen_config_title, Resource.String.header_subtitle, showMonitoringPill: false);
                AddSetupPanel(content);
                AddSettingsPanel(content);
                break;
            case MainPage.Logs:
                AddPageHeader(content, Resource.String.screen_logs_title, Resource.String.screen_logs_subtitle, showMonitoringPill: false, chipResourceId: Resource.String.logs_recent_events);
                AddLogsTimelinePanel(content);
                break;
        }

        return scrollView;
    }

    private void AddTopAppBar(FrameLayout frame)
    {
        var appBar = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical,
            Background = CreateRoundRect(BackgroundColor, 0)
        };
        appBar.SetPadding(Dp(24), Dp(32), Dp(24), Dp(16));

        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);

        var brand = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        brand.SetGravity(GravityFlags.CenterVertical);
        brand.AddView(CreateIcon(Resource.Drawable.ic_shield_24, PrimaryColor, 24));
        brand.AddView(CreateText(GetString(Resource.String.app_name), 24, PrimaryColor, bold: true, letterSpacing: -0.04f), LayoutParams(left: 12));
        row.AddView(brand, LayoutParams(width: 0, weight: 1));

        appBar.AddView(row);

        var frameParams = MatchFrameLayoutParams(height: ViewGroup.LayoutParams.WrapContent);
        frameParams.Gravity = GravityFlags.Top;
        frame.AddView(appBar, frameParams);
    }

    private void AddPageHeader(
        LinearLayout content,
        int titleResourceId,
        int subtitleResourceId,
        bool showMonitoringPill,
        int? chipResourceId = null)
    {
        var section = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        section.SetPadding(Dp(8), 0, Dp(8), 0);

        section.AddView(CreateText(GetString(titleResourceId), 44, TextColor, bold: true, letterSpacing: -0.02f));

        var metaRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        metaRow.SetGravity(GravityFlags.CenterVertical);
        metaRow.AddView(CreateText(GetString(subtitleResourceId), 16, MutedTextColor, letterSpacing: 0.03f), LayoutParams(width: 0, right: 12, weight: 1));

        if (showMonitoringPill)
        {
            _monitoringStatusPill = CreateMonitoringPill();
            metaRow.AddView(_monitoringStatusPill, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));
        }
        else if (chipResourceId.HasValue)
        {
            metaRow.AddView(CreateStaticPill(GetString(chipResourceId.Value)), LayoutParams(width: ViewGroup.LayoutParams.WrapContent));
        }

        section.AddView(metaRow, LayoutParams(top: 12));
        content.AddView(section);
    }

    private void AddProtectionStatusPanel(LinearLayout content)
    {
        var panel = CreatePanel(SurfaceColor, elevationDp: 2);
        panel.AddView(CreateSectionLabel(GetString(Resource.String.section_protection_status), PrimaryColor), LayoutParams(bottom: 16));

        _protectionTitle = CreateText(string.Empty, 20, TextColor, bold: true);
        panel.AddView(_protectionTitle);

        _protectionHelper = CreateText(string.Empty, 14, MutedTextColor);
        panel.AddView(_protectionHelper, LayoutParams(top: 4, bottom: 4));

        content.AddView(panel, LayoutParams(top: 24));
    }

    private void AddReadinessPanel(LinearLayout content)
    {
        var panel = CreatePanel(SurfaceColor, elevationDp: 2);
        panel.AddView(CreateSectionLabel(GetString(Resource.String.section_system_readiness), PrimaryColor), LayoutParams(bottom: 4));

        _monitoringValue = AddDiagnosticRow(panel, Resource.String.diagnostics_monitoring, primaryValue: true);
        _heartbeatValue = AddDiagnosticRow(panel, Resource.String.diagnostics_heartbeat);
        _screenValue = AddDiagnosticRow(panel, Resource.String.diagnostics_screen);

        _accessibilityStatusText = AddPermissionRow(
            panel,
            Resource.String.permission_accessibility_title,
            Resource.String.permission_accessibility_helper,
            Resource.String.status_enabled,
            out _accessibilityActionButton,
            () => StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent()));

        AddDivider(panel, top: 16, bottom: 16);

        _mediaStatusText = AddPermissionRow(
            panel,
            Resource.String.permission_media_title,
            Resource.String.permission_media_helper,
            Resource.String.status_disabled,
            out _mediaActionButton,
            () => StartActivity(AndroidPermissionStatus.CreateNotificationListenerSettingsIntent()));

        content.AddView(panel, LayoutParams(top: 24));
    }

    private void AddSetupPanel(LinearLayout content)
    {
        var panel = CreatePanel(SurfaceColor, elevationDp: 2);
        panel.AddView(CreateSectionLabel(GetString(Resource.String.section_setup_guide), PrimaryColor), LayoutParams(bottom: 16));

        panel.AddView(CreateText(GetString(Resource.String.setup_disclosure_title), 20, TextColor, bold: true));
        _disclosureStatusText = CreateText(string.Empty, 14, MutedTextColor);
        panel.AddView(_disclosureStatusText, LayoutParams(top: 6));

        _disclosureActionButton = CreateSmallActionButton(GetString(Resource.String.action_accept_disclosure), AcceptPermissionDisclosure);
        panel.AddView(_disclosureActionButton, LayoutParams(top: 12, width: ViewGroup.LayoutParams.WrapContent));

        AddDivider(panel, top: 18, bottom: 2);

        _accessibilityStatusText = AddPermissionRow(
            panel,
            Resource.String.permission_accessibility_title,
            Resource.String.permission_accessibility_helper,
            Resource.String.status_disabled,
            out _accessibilityActionButton,
            () => StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent()));

        AddDivider(panel, top: 16, bottom: 2);

        _mediaStatusText = AddPermissionRow(
            panel,
            Resource.String.permission_media_title,
            Resource.String.permission_media_helper,
            Resource.String.status_disabled,
            out _mediaActionButton,
            () => StartActivity(AndroidPermissionStatus.CreateNotificationListenerSettingsIntent()));

        content.AddView(panel, LayoutParams(top: 24));
    }

    private void AddSettingsPanel(LinearLayout content)
    {
        var panel = CreatePanel(SurfaceColor, elevationDp: 2);
        panel.AddView(CreateSectionLabel(GetString(Resource.String.section_settings), PrimaryColor), LayoutParams(bottom: 4));

        _idleLockToggleTrack = CreateToggle(ToggleIdleLock, out _idleLockToggleKnob);
        AddToggleRow(
            panel,
            Resource.String.setting_idle_lock_title,
            Resource.String.setting_idle_lock_helper,
            _idleLockToggleTrack,
            top: 20);

        _timeoutInput = AddNumberField(panel, top: 24);

        AddDivider(panel, top: 24, bottom: 24);

        _mediaPauseToggleTrack = CreateToggle(ToggleMediaPause, out _mediaPauseToggleKnob);
        AddToggleRow(
            panel,
            Resource.String.setting_media_pause_title,
            Resource.String.setting_media_pause_helper,
            _mediaPauseToggleTrack,
            top: 0);

        _videoAppBlockListContainer = AddBlockListField(panel, top: 24);

        content.AddView(panel, LayoutParams(top: 24));
    }

    private void AddLogsTimelinePanel(LinearLayout content)
    {
        var panel = CreatePanel(SurfaceContainerLowColor, elevationDp: 1);

        var titleRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        titleRow.SetGravity(GravityFlags.CenterVertical);
        titleRow.AddView(CreateIcon(Resource.Drawable.ic_receipt_long_24, MutedTextColor, 14));
        titleRow.AddView(CreateSectionLabel(GetString(Resource.String.section_event_timeline), MutedTextColor), LayoutParams(left: 8));
        panel.AddView(titleRow, LayoutParams(bottom: 2));

        AddTimelineEvent(panel, Resource.String.logs_event_lock_result, out _logLockTime, out _logLockDetail, primaryDot: true);
        AddTimelineEvent(panel, Resource.String.logs_event_media_pause, out _logMediaTime, out _logMediaDetail);
        AddTimelineEvent(panel, Resource.String.logs_event_last_touch, out _logTouchTime, out _logTouchDetail, addDivider: false);

        panel.AddView(CreateText(GetString(Resource.String.logs_current_state_hint), 12, MutedTextColor), LayoutParams(top: 16));
        content.AddView(panel, LayoutParams(top: 24));
    }

    private void AddBottomNav(FrameLayout frame)
    {
        _bottomNav = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateTopRoundRect(BackgroundColor, 16)
        };
        _bottomNav.SetGravity(GravityFlags.Center);
        _bottomNav.SetPadding(Dp(16), Dp(12), Dp(16), Dp(12));
        _bottomNav.Elevation = Dp(8);

        RenderBottomNav();

        var frameParams = MatchFrameLayoutParams(height: ViewGroup.LayoutParams.WrapContent);
        frameParams.Gravity = GravityFlags.Bottom;
        frame.AddView(_bottomNav, frameParams);
    }

    private void RenderBottomNav()
    {
        if (_bottomNav is null)
        {
            return;
        }

        _bottomNav.RemoveAllViews();
        _bottomNav.AddView(CreateNavSlot(CreateNavItem(Resource.Drawable.ic_dashboard_24, GetString(Resource.String.nav_status), MainPage.Status)), LayoutParams(width: 0, weight: 1));
        _bottomNav.AddView(CreateNavSlot(CreateNavItem(Resource.Drawable.ic_settings_24, GetString(Resource.String.nav_config), MainPage.Config)), LayoutParams(width: 0, weight: 1));
        _bottomNav.AddView(CreateNavSlot(CreateNavItem(Resource.Drawable.ic_receipt_long_24, GetString(Resource.String.nav_logs), MainPage.Logs)), LayoutParams(width: 0, weight: 1));
    }

    private void SelectPage(MainPage page)
    {
        if (_selectedPage == page)
        {
            return;
        }

        _selectedPage = page;
        RenderSelectedPage();
    }

    private LinearLayout CreatePanel(Color color, int elevationDp)
    {
        var panel = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical,
            Background = CreateRoundRect(color, 8)
        };
        panel.SetPadding(Dp(24), Dp(24), Dp(24), Dp(24));
        panel.Elevation = Dp(elevationDp);
        return panel;
    }

    private TextView AddPermissionRow(
        LinearLayout panel,
        int titleResourceId,
        int helperResourceId,
        int initialStatusResourceId,
        out TextView actionButton,
        Action action)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);

        var copy = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        copy.AddView(CreateText(GetString(titleResourceId), 16, TextColor, bold: true));
        copy.AddView(CreateText(GetString(helperResourceId), 14, MutedTextColor), LayoutParams(top: 2));

        var status = CreateText(GetString(initialStatusResourceId), 14, PrimaryColor, bold: true);
        copy.AddView(status, LayoutParams(top: 4));

        row.AddView(copy, LayoutParams(width: 0, right: 12, weight: 1));
        actionButton = CreateSmallActionButton(GetString(Resource.String.action_enable_permission), action);
        row.AddView(actionButton, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        panel.AddView(row, LayoutParams(top: 16));
        return status;
    }

    private void AddToggleRow(LinearLayout panel, int titleResourceId, int helperResourceId, FrameLayout toggle, int top)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);

        var copy = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        copy.AddView(CreateText(GetString(titleResourceId), 16, TextColor, bold: true));
        copy.AddView(CreateText(GetString(helperResourceId), 14, MutedTextColor), LayoutParams(top: 2));

        row.AddView(copy, LayoutParams(width: 0, right: 16, weight: 1));
        row.AddView(toggle, LayoutParams(width: Dp(48), height: Dp(24)));

        panel.AddView(row, LayoutParams(top: top));
    }

    private EditText AddNumberField(LinearLayout panel, int top)
    {
        var group = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        group.AddView(CreateText(GetString(Resource.String.setting_timeout_title), 16, TextColor, bold: true), LayoutParams(bottom: 8));

        var input = CreateInput(GetString(Resource.String.setting_timeout_hint), InputTypes.ClassNumber, 18, bold: true);
        input.SetMinHeight(Dp(56));
        input.SetSingleLine(true);
        input.TextChanged += (_, _) => AutoSaveAfterInputChanged();
        input.FocusChange += (_, args) =>
        {
            if (!args.HasFocus)
            {
                TrySaveCurrentSettings(showValidationErrors: true);
            }
        };
        group.AddView(input);

        panel.AddView(group, LayoutParams(top: top));
        return input;
    }

    private LinearLayout AddBlockListField(LinearLayout panel, int top)
    {
        var group = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        group.AddView(CreateText(GetString(Resource.String.setting_blocklist_title), 14, MutedTextColor, bold: true), LayoutParams(bottom: 8));
        group.AddView(CreateText(GetString(Resource.String.setting_blocklist_helper), 13, MutedTextColor), LayoutParams(bottom: 10));

        var list = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        group.AddView(list);

        var actionRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        actionRow.SetGravity(GravityFlags.CenterVertical);
        actionRow.AddView(CreateSmallActionButton(GetString(Resource.String.action_select_media_apps), ShowMediaAppPicker), LayoutParams(width: ViewGroup.LayoutParams.WrapContent));
        group.AddView(actionRow, LayoutParams(top: 10));

        panel.AddView(group, LayoutParams(top: top));
        return list;
    }

    private TextView AddDiagnosticRow(LinearLayout panel, int labelResourceId, bool primaryValue = false, bool monoValue = false, bool smallValue = false)
    {
        var wrapper = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(0, 0, 0, Dp(8));

        row.AddView(CreateText(GetString(labelResourceId), 14, MutedTextColor, bold: true), LayoutParams(width: 0, right: 12, weight: 1));

        var value = CreateText(string.Empty, smallValue ? 12 : 14, primaryValue ? PrimaryColor : TextColor, bold: !monoValue);
        value.Gravity = GravityFlags.End;
        value.SetSingleLine(true);
        value.Ellipsize = TextUtils.TruncateAt.End;
        if (monoValue)
        {
            value.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
        }

        row.AddView(value, LayoutParams(width: 0, weight: 1));
        wrapper.AddView(row);
        AddDivider(wrapper, top: 0, bottom: 0);

        panel.AddView(wrapper, LayoutParams(top: 14));
        return value;
    }

    private void AddTimelineEvent(
        LinearLayout panel,
        int titleResourceId,
        out TextView timeText,
        out TextView detailText,
        bool primaryDot = false,
        bool addDivider = true)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };

        var marker = new FrameLayout(this);
        marker.AddView(CreateTimelineDot(primaryDot), new FrameLayout.LayoutParams(Dp(10), Dp(10))
        {
            Gravity = GravityFlags.Top | GravityFlags.CenterHorizontal,
            TopMargin = Dp(6)
        });
        row.AddView(marker, LayoutParams(width: Dp(22), right: 8));

        var copy = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        var titleRow = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal
        };
        titleRow.SetGravity(GravityFlags.CenterVertical);
        titleRow.AddView(CreateText(GetString(titleResourceId), 14, TextColor, bold: true), LayoutParams(width: 0, right: 8, weight: 1));

        timeText = CreateText(string.Empty, 12, MutedTextColor);
        timeText.Gravity = GravityFlags.End;
        timeText.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
        titleRow.AddView(timeText, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        copy.AddView(titleRow);

        detailText = CreateText(string.Empty, 13, MutedTextColor);
        detailText.SetSingleLine(true);
        detailText.Ellipsize = TextUtils.TruncateAt.End;
        copy.AddView(detailText, LayoutParams(top: 2));

        row.AddView(copy, LayoutParams(width: 0, weight: 1));
        panel.AddView(row, LayoutParams(top: 16));

        if (addDivider)
        {
            AddDivider(panel, top: 14, bottom: 0);
        }
    }

    private LinearLayout CreateMonitoringPill()
    {
        var pill = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(PrimaryContainerColor, 12)
        };
        pill.SetGravity(GravityFlags.CenterVertical);
        pill.SetPadding(Dp(12), Dp(4), Dp(12), Dp(4));
        pill.Elevation = Dp(2);

        _monitoringStatusDot = new View(this)
        {
            Background = CreateRoundRect(PrimaryColor, 999)
        };
        pill.AddView(_monitoringStatusDot, LayoutParams(width: Dp(8), height: Dp(8), right: 6));

        _monitoringStatusText = CreateText(GetString(Resource.String.status_monitoring), 14, OnPrimaryContainerColor, bold: true);
        pill.AddView(_monitoringStatusText);

        return pill;
    }

    private LinearLayout CreateStaticPill(string text)
    {
        var pill = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(PrimaryContainerColor, 12)
        };
        pill.SetGravity(GravityFlags.CenterVertical);
        pill.SetPadding(Dp(12), Dp(4), Dp(12), Dp(4));
        pill.Elevation = Dp(2);
        pill.AddView(CreateText(text, 14, OnPrimaryContainerColor, bold: true));
        return pill;
    }

    private View CreateTimelineDot(bool primary)
    {
        return new View(this)
        {
            Background = CreateRoundRect(primary ? PrimaryColor : OutlineColor, 999)
        };
    }

    private FrameLayout CreateToggle(Action toggleAction, out View knob)
    {
        var track = new FrameLayout(this)
        {
            Background = CreateRoundRect(SurfaceContainerHighColor, 12),
            Clickable = true
        };
        track.Click += (_, _) => toggleAction();

        knob = new View(this)
        {
            Background = CreateRoundRect(OutlineColor, 999)
        };
        track.AddView(knob, ToggleKnobParams(false));

        return track;
    }

    private void ToggleIdleLock()
    {
        var nextEnabled = !_idleLockEnabled;
        if (nextEnabled && !AndroidPermissionStatus.IsAccessibilityServiceEnabled(this))
        {
            ShowAccessibilityRequiredDialog();
            return;
        }

        if (nextEnabled && !_permissionDisclosureAccepted)
        {
            ShowMessage(GetString(Resource.String.error_disclosure_required));
            return;
        }

        var previousEnabled = _idleLockEnabled;
        _idleLockEnabled = nextEnabled;
        ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, _idleLockEnabled);
        if (!TrySaveCurrentSettings(showValidationErrors: true))
        {
            _idleLockEnabled = previousEnabled;
            ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, _idleLockEnabled);
        }
    }

    private void ToggleMediaPause()
    {
        var nextEnabled = !_mediaPauseEnabled;
        if (nextEnabled && !_permissionDisclosureAccepted)
        {
            ShowMessage(GetString(Resource.String.error_disclosure_required));
            return;
        }

        var previousEnabled = _mediaPauseEnabled;
        _mediaPauseEnabled = nextEnabled;
        ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, _mediaPauseEnabled);
        if (!TrySaveCurrentSettings(showValidationErrors: true))
        {
            _mediaPauseEnabled = previousEnabled;
            ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, _mediaPauseEnabled);
        }
    }

    private void ApplyToggle(FrameLayout? track, View? knob, bool enabled)
    {
        if (track is null || knob is null)
        {
            return;
        }

        track.Background = CreateRoundRect(enabled ? PrimaryColor : SurfaceContainerHighColor, 12);
        knob.Background = CreateRoundRect(enabled ? Color.White : OutlineColor, 999);
        knob.LayoutParameters = ToggleKnobParams(enabled);
    }

    private EditText CreateInput(string hint, InputTypes inputType, float textSize, bool bold)
    {
        var input = new EditText(this)
        {
            Hint = hint,
            InputType = inputType,
            TextSize = textSize,
            Background = CreateRoundRect(SurfaceContainerHighColor, 8)
        };
        input.SetTextColor(TextColor);
        input.SetHintTextColor(MutedTextColor);
        input.SetPadding(Dp(16), Dp(12), Dp(16), Dp(12));
        if (bold)
        {
            input.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        }

        return input;
    }

    private TextView CreateSmallActionButton(string text, Action action)
    {
        var button = CreateText(text, 14, OnSecondaryContainerColor, bold: true);
        button.Gravity = GravityFlags.Center;
        button.SetPadding(Dp(16), Dp(8), Dp(16), Dp(8));
        button.Background = CreateRoundRect(SecondaryContainerColor, 8);
        button.Clickable = true;
        button.Click += (_, _) => action();
        return button;
    }

    private FrameLayout CreateIconButton(int drawableResourceId, Color color)
    {
        var button = new FrameLayout(this)
        {
            Background = CreateRoundRect(Color.Transparent, 999),
            Clickable = true
        };

        var icon = CreateIcon(drawableResourceId, color, 24);
        var iconParams = new FrameLayout.LayoutParams(Dp(24), Dp(24))
        {
            Gravity = GravityFlags.Center
        };
        button.AddView(icon, iconParams);
        return button;
    }

    private ImageView CreateIcon(int drawableResourceId, Color color, int sizeDp)
    {
        var icon = new ImageView(this);
        icon.SetImageResource(drawableResourceId);
        icon.SetColorFilter(color);
        icon.SetAdjustViewBounds(true);
        icon.LayoutParameters = LayoutParams(width: Dp(sizeDp), height: Dp(sizeDp));
        return icon;
    }

    private FrameLayout CreateNavSlot(View item)
    {
        var slot = new FrameLayout(this);
        var itemParams = new FrameLayout.LayoutParams(
            ViewGroup.LayoutParams.WrapContent,
            ViewGroup.LayoutParams.WrapContent)
        {
            Gravity = GravityFlags.Center
        };
        slot.AddView(item, itemParams);
        return slot;
    }

    private LinearLayout CreateNavItem(int iconResourceId, string label, MainPage page)
    {
        var active = _selectedPage == page;
        var item = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical,
            Background = active ? CreateRoundRect(PrimaryColor, 16) : CreateRoundRect(Color.Transparent, 0),
            Clickable = true
        };
        item.SetGravity(GravityFlags.Center);
        item.SetPadding(active ? Dp(20) : Dp(8), active ? Dp(4) : Dp(8), active ? Dp(20) : Dp(8), active ? Dp(4) : Dp(8));
        item.Click += (_, _) => SelectPage(page);

        var color = active ? Color.White : MutedTextColor;
        item.AddView(CreateIcon(iconResourceId, color, 24), LayoutParams(bottom: 4));
        item.AddView(CreateText(label, 11, color, bold: true, letterSpacing: 0.08f));
        return item;
    }

    private TextView CreateSectionLabel(string text, Color color)
    {
        return CreateText(text.ToUpperInvariant(), 14, color, bold: true, letterSpacing: 0.12f);
    }

    private TextView CreateText(string text, float sizeSp, Color color, bool bold = false, float letterSpacing = 0)
    {
        var textView = new TextView(this)
        {
            Text = text,
            TextSize = sizeSp,
            LetterSpacing = letterSpacing
        };
        textView.SetTextColor(color);
        textView.SetLineSpacing(0, 1.15f);
        if (bold)
        {
            textView.SetTypeface(Typeface.Default, TypefaceStyle.Bold);
        }

        return textView;
    }

    private void AddDivider(LinearLayout root, int top, int bottom)
    {
        var divider = new View(this);
        divider.SetBackgroundColor(SurfaceContainerColor);
        root.AddView(divider, LayoutParams(top: top, bottom: bottom, height: Dp(1)));
    }

    private void AcceptPermissionDisclosure()
    {
        if (_settingsStore is null)
        {
            return;
        }

        _permissionDisclosureAccepted = true;
        var settings = _settingsStore.Load() with { PermissionDisclosureAccepted = true };
        _settingsStore.Save(settings);
        ShowMessage(GetString(Resource.String.toast_disclosure_accepted));
        RefreshUi();
    }

    private void ShowAccessibilityRequiredDialog()
    {
        var builder = new AlertDialog.Builder(this);
        builder.SetTitle(GetString(Resource.String.dialog_accessibility_required_title));
        builder.SetMessage(GetString(Resource.String.dialog_accessibility_required_message));
        builder.SetPositiveButton(GetString(Resource.String.action_open_accessibility_settings), (_, _) =>
            StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent()));
        builder.SetNegativeButton(Android.Resource.String.Cancel, (_, _) => { });
        builder.Show();
    }

    private void RenderVideoAppBlockList()
    {
        if (_videoAppBlockListContainer is null)
        {
            return;
        }

        _videoAppBlockListContainer.RemoveAllViews();
        var packageNames = _videoAppBlockList
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (packageNames.Length == 0)
        {
            var emptyText = CreateText(GetString(Resource.String.setting_blocklist_empty), 14, MutedTextColor);
            emptyText.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
            emptyText.Background = CreateRoundRect(SurfaceContainerLowColor, 8);
            _videoAppBlockListContainer.AddView(emptyText);
            return;
        }

        foreach (var packageName in packageNames)
        {
            _videoAppBlockListContainer.AddView(CreateBlockedAppRow(packageName), LayoutParams(bottom: 8));
        }
    }

    private LinearLayout CreateBlockedAppRow(string packageName)
    {
        var displayInfo = ResolveAppDisplayInfo(packageName);
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(SurfaceContainerLowColor, 8)
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(Dp(12), Dp(10), Dp(12), Dp(10));

        row.AddView(CreateAppIconView(displayInfo), LayoutParams(width: Dp(44), height: Dp(44)));

        var label = CreateText(displayInfo.Label, 16, TextColor, bold: true);
        label.SetSingleLine(true);
        label.Ellipsize = TextUtils.TruncateAt.End;
        row.AddView(label, LayoutParams(left: 12, right: 8, width: 0, weight: 1));

        row.AddView(CreateSmallActionButton(
            GetString(Resource.String.action_remove_video_app),
            () => RemoveVideoAppFromBlockList(packageName)), LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        return row;
    }

    private FrameLayout CreateAppIconView(AppDisplayInfo displayInfo)
    {
        var iconFrame = new FrameLayout(this)
        {
            Background = CreateRoundRect(SurfaceContainerHighColor, 8)
        };

        if (displayInfo.Icon is not null)
        {
            var icon = new ImageView(this);
            icon.SetImageDrawable(displayInfo.Icon);
            icon.SetAdjustViewBounds(true);
            var iconParams = new FrameLayout.LayoutParams(Dp(32), Dp(32))
            {
                Gravity = GravityFlags.Center
            };
            iconFrame.AddView(icon, iconParams);
        }
        else
        {
            var fallbackIcon = CreateIcon(Resource.Drawable.ic_settings_24, MutedTextColor, 28);
            var iconParams = new FrameLayout.LayoutParams(Dp(28), Dp(28))
            {
                Gravity = GravityFlags.Center
            };
            iconFrame.AddView(fallbackIcon, iconParams);
        }

        return iconFrame;
    }

    private AppDisplayInfo ResolveAppDisplayInfo(string packageName)
    {
        var packageManager = PackageManager;
        if (packageManager is null)
        {
            return new AppDisplayInfo(GetString(Resource.String.setting_blocklist_unknown_app), null);
        }

        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            var icon = packageManager.GetApplicationIcon(applicationInfo);
            return new AppDisplayInfo(
                string.IsNullOrWhiteSpace(label) ? GetString(Resource.String.setting_blocklist_unknown_app) : label,
                icon);
        }
        catch (Exception)
        {
            return new AppDisplayInfo(GetString(Resource.String.setting_blocklist_unknown_app), null);
        }
    }

    private void RemoveVideoAppFromBlockList(string packageName)
    {
        _videoAppBlockList = _videoAppBlockList
            .Where(item => !string.Equals(
                PackageListParser.NormalizePackageName(item),
                PackageListParser.NormalizePackageName(packageName),
                StringComparison.OrdinalIgnoreCase))
            .ToArray();

        RenderVideoAppBlockList();
        TrySaveCurrentSettings(showValidationErrors: true);
        ShowMessage(GetString(Resource.String.toast_media_app_unblocked));
    }

    private void ShowMediaAppPicker()
    {
        if (_videoAppBlockListContainer is null)
        {
            return;
        }

        var mediaApps = LoadInstalledMediaApps();
        if (mediaApps.Count == 0)
        {
            ShowMessage(GetString(Resource.String.toast_no_installed_media_apps));
            return;
        }

        var selectedPackages = _videoAppBlockList
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var list = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };

        foreach (var mediaApp in mediaApps)
        {
            list.AddView(CreateMediaAppPickerRow(mediaApp, selectedPackages), LayoutParams(bottom: 8));
        }

        var scrollView = new ScrollView(this);
        scrollView.AddView(list, new ScrollView.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            ViewGroup.LayoutParams.WrapContent));
        scrollView.SetPadding(Dp(2), Dp(8), Dp(2), Dp(8));

        var builder = new AlertDialog.Builder(this);
        builder.SetTitle(GetString(Resource.String.dialog_select_media_apps_title));
        builder.SetView(scrollView);
        builder.SetPositiveButton(GetString(Resource.String.action_confirm_selection), (_, _) =>
        {
            SaveSelectedMediaApps(selectedPackages);
        });
        builder.SetNegativeButton(Android.Resource.String.Cancel, (_, _) => { });
        builder.Show();
    }

    private LinearLayout CreateMediaAppPickerRow(MediaAppInfo mediaApp, ISet<string> selectedPackages)
    {
        var normalizedPackageName = PackageListParser.NormalizePackageName(mediaApp.PackageName);
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(SurfaceContainerLowColor, 8),
            Clickable = true
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(Dp(12), Dp(10), Dp(12), Dp(10));

        row.AddView(CreateAppIconView(new AppDisplayInfo(mediaApp.Label, mediaApp.Icon)), LayoutParams(width: Dp(44), height: Dp(44)));

        var label = CreateText(mediaApp.Label, 16, TextColor, bold: true);
        label.SetSingleLine(true);
        label.Ellipsize = TextUtils.TruncateAt.End;
        row.AddView(label, LayoutParams(left: 12, right: 8, width: 0, weight: 1));

        var checkBox = new CheckBox(this)
        {
            Checked = selectedPackages.Contains(normalizedPackageName)
        };
        row.AddView(checkBox, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        row.Click += (_, _) =>
        {
            checkBox.Checked = !checkBox.Checked;
        };

        checkBox.CheckedChange += (_, args) =>
        {
            if (args.IsChecked)
            {
                selectedPackages.Add(normalizedPackageName);
            }
            else
            {
                selectedPackages.Remove(normalizedPackageName);
            }
        };

        return row;
    }

    private void SaveSelectedMediaApps(IReadOnlyCollection<string> selectedPackages)
    {
        var normalizedSelection = selectedPackages
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _videoAppBlockList = normalizedSelection;
        RenderVideoAppBlockList();
        TrySaveCurrentSettings(showValidationErrors: true);
        ShowMessage(string.Format(GetString(Resource.String.toast_media_apps_selected), normalizedSelection.Length));
    }

    private IReadOnlyList<MediaAppInfo> LoadInstalledMediaApps()
    {
        var packageManager = PackageManager;
        if (packageManager is null)
        {
            return [];
        }

        var packageNames = QueryMediaAppPackageNames(packageManager);
        return packageNames
            .Select(packageName => CreateMediaAppInfo(packageManager, packageName))
            .Where(mediaApp => mediaApp is not null)
            .Cast<MediaAppInfo>()
            .OrderBy(mediaApp => mediaApp.Label, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(mediaApp => mediaApp.PackageName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private IReadOnlyList<string> QueryMediaAppPackageNames(Android.Content.PM.PackageManager packageManager)
    {
        var packageNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var intent in CreateMediaQueryIntents())
        {
            try
            {
                foreach (var resolveInfo in packageManager.QueryIntentActivities(intent, 0))
                {
                    var packageName = resolveInfo.ActivityInfo?.PackageName;
                    if (!string.IsNullOrWhiteSpace(packageName))
                    {
                        packageNames.Add(PackageListParser.NormalizePackageName(packageName));
                    }
                }
            }
            catch (Exception)
            {
                // Some OEM package managers reject broad media queries. Keep other query paths available.
            }
        }

        return packageNames
            .Where(packageName => packageName.Length > 0)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<Intent> CreateMediaQueryIntents()
    {
        yield return new Intent(Intent.ActionMain).AddCategory("android.intent.category.APP_VIDEO");
        yield return new Intent(Intent.ActionMain).AddCategory("android.intent.category.APP_MUSIC");
        yield return new Intent(Intent.ActionView).SetType("video/*");
        yield return new Intent(Intent.ActionView).SetType("audio/*");
    }

    private MediaAppInfo? CreateMediaAppInfo(Android.Content.PM.PackageManager packageManager, string packageName)
    {
        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            var icon = packageManager.GetApplicationIcon(applicationInfo);
            if (string.IsNullOrWhiteSpace(label))
            {
                return null;
            }

            return new MediaAppInfo(packageName, label, icon);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void AutoSaveAfterInputChanged()
    {
        if (_isApplyingSettingsToControls)
        {
            return;
        }

        TrySaveCurrentSettings(showValidationErrors: false);
    }

    private bool TrySaveCurrentSettings(bool showValidationErrors)
    {
        if (_settingsStore is null)
        {
            return false;
        }

        var currentSettings = _settingsStore.Load();
        var timeoutMinutes = currentSettings.TimeoutMinutes;
        if (_timeoutInput is not null)
        {
            if (!int.TryParse(_timeoutInput.Text, out timeoutMinutes))
            {
                if (showValidationErrors)
                {
                    ShowMessage(GetString(Resource.String.error_timeout_number));
                }

                return false;
            }

            var validation = IdleLockSettings.ValidateTimeoutMinutes(timeoutMinutes);
            if (!validation.IsValid)
            {
                if (showValidationErrors)
                {
                    ShowMessage(string.Format(
                        GetString(Resource.String.error_timeout_range),
                        IdleLockSettings.MinimumTimeoutMinutes,
                        IdleLockSettings.MaximumTimeoutMinutes));
                }

                return false;
            }
        }

        if ((_idleLockEnabled || _mediaPauseEnabled) && !_permissionDisclosureAccepted)
        {
            if (showValidationErrors)
            {
                ShowMessage(GetString(Resource.String.error_disclosure_required));
            }

            return false;
        }

        var settings = currentSettings with
        {
            PermissionDisclosureAccepted = _permissionDisclosureAccepted,
            IdleLockEnabled = _idleLockEnabled,
            TimeoutMinutes = timeoutMinutes,
            MediaPauseEnabled = _mediaPauseEnabled,
            VideoAppBlockList = PackageListParser.Parse(PackageListParser.Serialize(_videoAppBlockList))
        };

        _settingsStore.Save(settings);
        RefreshDiagnosticsUi(settings);
        return true;
    }

    private void RefreshUi()
    {
        if (_settingsStore is null || _diagnosticsStore is null)
        {
            return;
        }

        var settings = _settingsStore.Load();

        _permissionDisclosureAccepted = settings.PermissionDisclosureAccepted;
        _idleLockEnabled = settings.IdleLockEnabled;
        _mediaPauseEnabled = settings.MediaPauseEnabled;
        _videoAppBlockList = settings.VideoAppBlockList;

        UpdateDisclosureStatus(settings);
        ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, _idleLockEnabled);
        ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, _mediaPauseEnabled);

        _isApplyingSettingsToControls = true;
        try
        {
            if (_timeoutInput is not null)
            {
                _timeoutInput.Text = settings.TimeoutMinutes.ToString();
            }
        }
        finally
        {
            _isApplyingSettingsToControls = false;
        }

        RenderVideoAppBlockList();
        RefreshDiagnosticsUi(settings);
    }

    private void RefreshDiagnosticsUi(IdleLockSettings? settings = null)
    {
        if (_diagnosticsStore is null)
        {
            return;
        }

        settings ??= _settingsStore?.Load() ?? IdleLockSettings.Defaults;
        var diagnostics = _diagnosticsStore.Load();
        var accessibilityEnabled = AndroidPermissionStatus.IsAccessibilityServiceEnabled(this);
        var mediaAccessEnabled = AndroidPermissionStatus.IsNotificationListenerEnabled(this);
        var monitoringReady = settings.IdleLockEnabled && diagnostics.MonitoringActive && IsMonitoringFresh(diagnostics);

        UpdateMonitoringStatus(monitoringReady);
        UpdateProtectionStatus(settings, diagnostics, accessibilityEnabled);
        UpdatePermissionStatus(_accessibilityStatusText, _accessibilityActionButton, accessibilityEnabled);
        UpdatePermissionStatus(_mediaStatusText, _mediaActionButton, mediaAccessEnabled);

        SetText(_monitoringValue, monitoringReady
            ? GetString(Resource.String.diagnostics_state_active)
            : GetString(Resource.String.diagnostics_state_inactive));
        SetText(_heartbeatValue, FormatInstant(diagnostics.LastMonitoringHeartbeatAt));
        SetText(_screenValue, diagnostics.ScreenOn
            ? GetString(Resource.String.diagnostics_screen_on)
            : GetString(Resource.String.diagnostics_screen_off));
        SetText(_lastTouchValue, FormatInstant(diagnostics.LastTouchAt));
        SetText(_touchCountValue, diagnostics.TouchEventCount.ToString("N0"));
        SetText(_lastLockValue, LocalizeLockOutcome(diagnostics.LastLockOutcome));
        SetText(_lastMediaPauseValue, LocalizeMediaPauseOutcome(diagnostics.LastMediaPauseOutcome));

        SetText(_logLockTime, FormatInstant(diagnostics.LastLockAttemptAt));
        SetText(_logLockDetail, LocalizeLockOutcome(diagnostics.LastLockOutcome));
        SetText(_logMediaTime, FormatInstant(diagnostics.LastMediaPauseAt));
        SetText(_logMediaDetail, LocalizeMediaPauseOutcome(diagnostics.LastMediaPauseOutcome));
        SetText(_logTouchTime, FormatInstant(diagnostics.LastTouchAt));
        SetText(_logTouchDetail, diagnostics.LastTouchAt is null
            ? GetString(Resource.String.diagnostics_never)
            : string.Format(GetString(Resource.String.logs_touch_detail_format), diagnostics.TouchEventCount.ToString("N0")));
    }

    private void RefreshDiagnosticsUiAndScheduleNext()
    {
        if (!_diagnosticsRefreshActive)
        {
            return;
        }

        RefreshDiagnosticsUi();
        ScheduleDiagnosticsRefresh();
    }

    private void ScheduleDiagnosticsRefresh()
    {
        if (!_diagnosticsRefreshActive || _diagnosticsRefreshHandler is null || _diagnosticsRefreshRunnable is null)
        {
            return;
        }

        _diagnosticsRefreshHandler.RemoveCallbacks(_diagnosticsRefreshRunnable);
        _diagnosticsRefreshHandler.PostDelayed(_diagnosticsRefreshRunnable, DiagnosticsRefreshIntervalMilliseconds);
    }

    private void StopDiagnosticsRefresh()
    {
        if (_diagnosticsRefreshRunnable is not null)
        {
            _diagnosticsRefreshHandler?.RemoveCallbacks(_diagnosticsRefreshRunnable);
        }
    }

    private void UpdateDisclosureStatus(IdleLockSettings settings)
    {
        SetText(_disclosureStatusText, settings.PermissionDisclosureAccepted
            ? GetString(Resource.String.setup_disclosure_accepted)
            : GetString(Resource.String.setup_disclosure_body));

        if (_disclosureActionButton is not null)
        {
            _disclosureActionButton.Visibility = settings.PermissionDisclosureAccepted ? ViewStates.Gone : ViewStates.Visible;
        }
    }

    private void UpdateMonitoringStatus(bool active)
    {
        if (_monitoringStatusPill is null || _monitoringStatusDot is null || _monitoringStatusText is null)
        {
            return;
        }

        _monitoringStatusPill.Background = CreateRoundRect(active ? PrimaryContainerColor : SurfaceContainerHighColor, 12);
        _monitoringStatusDot.Background = CreateRoundRect(active ? PrimaryColor : OutlineColor, 999);
        _monitoringStatusText.Text = active ? GetString(Resource.String.status_monitoring) : GetString(Resource.String.status_not_running);
        _monitoringStatusText.SetTextColor(active ? OnPrimaryContainerColor : MutedTextColor);
    }

    private void UpdateProtectionStatus(IdleLockSettings settings, IdleLockDiagnostics diagnostics, bool accessibilityEnabled)
    {
        var monitoringFresh = IsMonitoringFresh(diagnostics);
        var lockFailed = diagnostics.LastLockOutcome.Code == LockOutcomeCode.ActionFailedOrUnsupported;
        var lockVerified = diagnostics.LastLockOutcome.Code == LockOutcomeCode.ActionSent;

        string title;
        string helper;
        Color titleColor;

        if (!settings.PermissionDisclosureAccepted)
        {
            title = GetString(Resource.String.status_review_permissions);
            helper = GetString(Resource.String.status_review_permissions_helper);
            titleColor = ErrorColor;
        }
        else if (!settings.IdleLockEnabled)
        {
            title = GetString(Resource.String.status_idle_lock_off);
            helper = GetString(Resource.String.status_idle_lock_off_helper);
            titleColor = MutedTextColor;
        }
        else if (!accessibilityEnabled)
        {
            title = GetString(Resource.String.status_accessibility_required);
            helper = GetString(Resource.String.status_accessibility_required_helper);
            titleColor = ErrorColor;
        }
        else if (!diagnostics.MonitoringActive || !monitoringFresh)
        {
            title = GetString(Resource.String.status_service_not_running);
            helper = GetString(Resource.String.status_service_not_running_helper);
            titleColor = ErrorColor;
        }
        else if (lockFailed)
        {
            title = GetString(Resource.String.status_lock_unsupported);
            helper = GetString(Resource.String.status_lock_unsupported_helper);
            titleColor = ErrorColor;
        }
        else if (lockVerified)
        {
            title = GetString(Resource.String.status_lock_verified);
            helper = GetString(Resource.String.status_lock_verified_helper);
            titleColor = PrimaryColor;
        }
        else
        {
            title = GetString(Resource.String.status_monitoring_ready);
            helper = GetString(Resource.String.status_monitoring_ready_helper);
            titleColor = PrimaryColor;
        }

        SetText(_protectionTitle, title);
        SetText(_protectionHelper, helper);

        if (_protectionTitle is not null)
        {
            _protectionTitle.SetTextColor(titleColor);
        }
    }

    private void UpdatePermissionStatus(TextView? statusText, TextView? actionButton, bool enabled)
    {
        if (statusText is not null)
        {
            statusText.Text = enabled ? GetString(Resource.String.status_enabled) : GetString(Resource.String.status_disabled);
            statusText.SetTextColor(enabled ? PrimaryColor : ErrorColor);
        }

        if (actionButton is null)
        {
            return;
        }

        actionButton.Text = enabled
            ? GetString(Resource.String.action_open_permission_settings)
            : GetString(Resource.String.action_enable_permission);
        actionButton.SetTextColor(enabled ? PrimaryColor : OnSecondaryContainerColor);
        actionButton.Background = CreateRoundRect(enabled ? Color.Transparent : SecondaryContainerColor, 8);
    }

    private string LocalizeLockOutcome(LockOutcome outcome)
    {
        return outcome.Code switch
        {
            LockOutcomeCode.NoAttempt => GetString(Resource.String.outcome_no_lock_attempt),
            LockOutcomeCode.ScreenAlreadyOff => GetString(Resource.String.outcome_screen_already_off),
            LockOutcomeCode.ActionFailedOrUnsupported => GetString(Resource.String.outcome_lock_failed),
            LockOutcomeCode.ActionSent => GetString(Resource.String.outcome_lock_sent),
            _ => outcome.Detail ?? GetString(Resource.String.outcome_no_lock_attempt)
        };
    }

    private string LocalizeMediaPauseOutcome(MediaPauseOutcome outcome)
    {
        return outcome.Code switch
        {
            MediaPauseOutcomeCode.NoDecision => GetString(Resource.String.outcome_no_media_pause),
            MediaPauseOutcomeCode.Disabled => GetString(Resource.String.outcome_media_disabled),
            MediaPauseOutcomeCode.MissingPermission => GetString(Resource.String.outcome_media_permission_missing),
            MediaPauseOutcomeCode.ManagerUnavailable => GetString(Resource.String.outcome_media_manager_unavailable),
            MediaPauseOutcomeCode.SessionsUnavailable => GetString(Resource.String.outcome_media_sessions_unavailable),
            MediaPauseOutcomeCode.NoEligiblePlayback => GetString(Resource.String.outcome_no_eligible_playback),
            MediaPauseOutcomeCode.PauseAttempted => GetString(Resource.String.outcome_pause_attempted),
            MediaPauseOutcomeCode.ListenerConnected => GetString(Resource.String.outcome_media_listener_connected),
            MediaPauseOutcomeCode.ListenerDisconnected => GetString(Resource.String.outcome_media_listener_disconnected),
            _ => outcome.Detail ?? GetString(Resource.String.outcome_no_media_pause)
        };
    }

    private static bool IsMonitoringFresh(IdleLockDiagnostics diagnostics)
    {
        if (diagnostics.LastMonitoringHeartbeatAt is null)
        {
            return false;
        }

        var elapsed = DateTimeOffset.UtcNow - diagnostics.LastMonitoringHeartbeatAt.Value;
        return elapsed.TotalMilliseconds <= MonitoringStaleAfterMilliseconds;
    }

    private string FormatInstant(DateTimeOffset? instant)
    {
        return instant?.ToLocalTime().ToString("HH:mm:ss") ?? GetString(Resource.String.diagnostics_never);
    }

    private static void SetText(TextView? textView, string text)
    {
        if (textView is not null)
        {
            textView.Text = text;
        }
    }

    private GradientDrawable CreateRoundRect(Color color, int radiusDp)
    {
        var drawable = new GradientDrawable();
        drawable.SetColor(color);
        drawable.SetCornerRadius(Dp(radiusDp));
        return drawable;
    }

    private GradientDrawable CreateTopRoundRect(Color color, int radiusDp)
    {
        var radius = Dp(radiusDp);
        var drawable = new GradientDrawable();
        drawable.SetColor(color);
        drawable.SetCornerRadii(new float[] { radius, radius, radius, radius, 0, 0, 0, 0 });
        return drawable;
    }

    private LinearLayout.LayoutParams LayoutParams(
        int top = 0,
        int bottom = 0,
        int left = 0,
        int right = 0,
        int width = ViewGroup.LayoutParams.MatchParent,
        int height = ViewGroup.LayoutParams.WrapContent,
        float weight = 0)
    {
        var layoutParams = new LinearLayout.LayoutParams(width, height)
        {
            Weight = weight
        };
        layoutParams.SetMargins(Dp(left), Dp(top), Dp(right), Dp(bottom));
        return layoutParams;
    }

    private FrameLayout.LayoutParams MatchFrameLayoutParams(
        int width = ViewGroup.LayoutParams.MatchParent,
        int height = ViewGroup.LayoutParams.MatchParent)
    {
        return new FrameLayout.LayoutParams(width, height);
    }

    private FrameLayout.LayoutParams ToggleKnobParams(bool enabled)
    {
        return new FrameLayout.LayoutParams(Dp(20), Dp(20))
        {
            Gravity = GravityFlags.CenterVertical | GravityFlags.Start,
            LeftMargin = enabled ? Dp(26) : Dp(2)
        };
    }

    private int Dp(int value)
    {
        return (int)Math.Round(value * Resources!.DisplayMetrics!.Density);
    }

    private void ShowMessage(string message)
    {
        Toast.MakeText(this, message, ToastLength.Short)?.Show();
    }

    private void HideKeyboard()
    {
        var inputMethodManager = GetSystemService(InputMethodService) as InputMethodManager;
        inputMethodManager?.HideSoftInputFromWindow(CurrentFocus?.WindowToken, HideSoftInputFlags.None);
    }
}
