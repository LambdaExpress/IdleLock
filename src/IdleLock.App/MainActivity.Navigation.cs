using Android.Graphics;
using Android.Views;
using Android.Widget;
using IdleLock.App.Services;

namespace IdleLock.App;

public sealed partial class MainActivity
{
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
        if (_selectedPage == page || _isPageTransitionRunning)
        {
            return;
        }

        var contentHost = _contentHost;
        if (contentHost is null)
        {
            _selectedPage = page;
            RenderSelectedPage();
            return;
        }

        _isPageTransitionRunning = true;
        var exitAnimation = contentHost.Animate();
        if (exitAnimation is null)
        {
            CompletePageTransition(page);
            return;
        }

        exitAnimation.Cancel();
        var bottomNav = _bottomNav;
        var bottomExitAnimation = bottomNav?.Animate();
        bottomExitAnimation?.Cancel();

        if (bottomExitAnimation is not null)
        {
            bottomExitAnimation
                .Alpha(0.72f)
                .ScaleX(BottomNavTransitionScale)
                .ScaleY(BottomNavTransitionScale)
                .SetDuration(PageTransitionOutMilliseconds)
                .Start();
        }

        exitAnimation
            .Alpha(0f)
            .TranslationY(Dp(8))
            .SetDuration(PageTransitionOutMilliseconds)
            .WithEndAction(new ActionRunnable(() => CompletePageTransition(page)))
            .Start();
    }

    private void CompletePageTransition(MainPage page)
    {
        var contentHost = _contentHost;
        if (contentHost is null)
        {
            _selectedPage = page;
            _isPageTransitionRunning = false;
            return;
        }

        _selectedPage = page;
        RenderSelectedPage();
        contentHost.Alpha = 0f;
        contentHost.TranslationY = Dp(8);
        var bottomNav = _bottomNav;
        var bottomEnterAnimation = bottomNav?.Animate();
        bottomEnterAnimation?.Cancel();

        if (bottomNav is not null && bottomEnterAnimation is not null)
        {
            bottomNav.Alpha = 0.72f;
            bottomNav.ScaleX = BottomNavTransitionScale;
            bottomNav.ScaleY = BottomNavTransitionScale;
            bottomEnterAnimation
                .Alpha(1f)
                .ScaleX(1f)
                .ScaleY(1f)
                .SetDuration(PageTransitionInMilliseconds)
                .Start();
        }

        var enterAnimation = contentHost.Animate();
        if (enterAnimation is null)
        {
            _isPageTransitionRunning = false;
            return;
        }

        enterAnimation
            .Alpha(1f)
            .TranslationY(0f)
            .SetDuration(PageTransitionInMilliseconds)
            .WithEndAction(new ActionRunnable(() => _isPageTransitionRunning = false))
            .Start();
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
}
