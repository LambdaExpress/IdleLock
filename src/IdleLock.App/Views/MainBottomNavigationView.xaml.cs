using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class MainBottomNavigationView : ContentView
{
    private static readonly Color ActiveNavBackground = Color.FromArgb("#00514A");
    private static readonly Color InactiveNavBackground = Colors.Transparent;
    private static readonly Color ActiveNavText = Colors.White;
    private static readonly Color InactiveNavText = Color.FromArgb("#3F4947");

    public MainBottomNavigationView()
    {
        InitializeComponent();
    }

    public event EventHandler<MainTabSelectedEventArgs>? TabSelected;

    public void Select(MainTab tab)
    {
        SetNavItem(
            StatusNavItem,
            StatusNavIcon,
            StatusNavLabel,
            tab == MainTab.Status,
            activeIcon: "ic_dashboard_white_24",
            inactiveIcon: "ic_dashboard_muted_24");
        SetNavItem(
            ConfigNavItem,
            ConfigNavIcon,
            ConfigNavLabel,
            tab == MainTab.Config,
            activeIcon: "ic_settings_white_24",
            inactiveIcon: "ic_settings_muted_24");
        SetNavItem(
            LogsNavItem,
            LogsNavIcon,
            LogsNavLabel,
            tab == MainTab.Logs,
            activeIcon: "ic_receipt_white_24",
            inactiveIcon: "ic_receipt_muted_24");
    }

    private void OnStatusTabTapped(object? sender, TappedEventArgs e)
    {
        RaiseTabSelected(MainTab.Status);
    }

    private void OnConfigTabTapped(object? sender, TappedEventArgs e)
    {
        RaiseTabSelected(MainTab.Config);
    }

    private void OnLogsTabTapped(object? sender, TappedEventArgs e)
    {
        RaiseTabSelected(MainTab.Logs);
    }

    private void RaiseTabSelected(MainTab tab)
    {
        TabSelected?.Invoke(this, new MainTabSelectedEventArgs(tab));
    }

    private static void SetNavItem(
        Border container,
        Image icon,
        Label label,
        bool active,
        string activeIcon,
        string inactiveIcon)
    {
        container.BackgroundColor = active ? ActiveNavBackground : InactiveNavBackground;
        container.Padding = active ? new Thickness(20, 4) : new Thickness(8);
        icon.Source = ImageSource.FromFile(active ? activeIcon : inactiveIcon);
        label.TextColor = active ? ActiveNavText : InactiveNavText;
    }
}

public enum MainTab
{
    Status,
    Config,
    Logs
}

public sealed class MainTabSelectedEventArgs : EventArgs
{
    public MainTabSelectedEventArgs(MainTab tab)
    {
        Tab = tab;
    }

    public MainTab Tab { get; }
}
