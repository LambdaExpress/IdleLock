using Android.Views;
using Android.Widget;

namespace IdleLock.App;

public sealed partial class MainActivity
{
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
        _mediaAppBlockListContainer = null;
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
}
