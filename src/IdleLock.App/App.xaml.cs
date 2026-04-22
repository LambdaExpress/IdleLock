using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();
        _serviceProvider = serviceProvider;
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_serviceProvider.GetRequiredService<MainPage>());
    }
}
