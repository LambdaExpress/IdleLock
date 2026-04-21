using Android.Views;
using Android.Widget;
using IdleLock.App.Infrastructure;

namespace IdleLock.App;

public sealed partial class MainActivity
{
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

        _mediaAppBlockListContainer = AddBlockListField(panel, top: 24);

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
}
