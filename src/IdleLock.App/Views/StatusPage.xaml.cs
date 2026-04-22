using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class StatusPage : ContentPage
{
    private readonly StatusViewModel _viewModel;
    private IDispatcherTimer? _refreshTimer;

    public StatusPage(StatusViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.EffectRaised += OnEffectRaised;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
        _refreshTimer ??= CreateRefreshTimer();
        _refreshTimer.Start();
    }

    protected override void OnDisappearing()
    {
        _refreshTimer?.Stop();
        base.OnDisappearing();
    }

    private IDispatcherTimer CreateRefreshTimer()
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (_, _) => _viewModel.Refresh();
        return timer;
    }

    private void OnEffectRaised(object? sender, UiEffect effect)
    {
        if (effect.Kind == UiEffectKind.OpenAccessibilitySettings)
        {
            Android.App.Application.Context.StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent());
        }
        else if (effect.Kind == UiEffectKind.OpenNotificationListenerSettings)
        {
            Android.App.Application.Context.StartActivity(AndroidPermissionStatus.CreateNotificationListenerSettingsIntent());
        }
    }
}
