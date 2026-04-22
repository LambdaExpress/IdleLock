using IdleLock.App.Presentation;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class LogsPage : ContentPage
{
    private readonly StatusViewModel _viewModel;
    private IDispatcherTimer? _refreshTimer;

    public LogsPage(StatusViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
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

}
