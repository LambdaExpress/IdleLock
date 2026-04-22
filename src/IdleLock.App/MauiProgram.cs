using Android.Content;
using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;
using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Hosting;

namespace IdleLock.App;

public static class MauiProgram
{
    private const long MonitoringStaleAfterMilliseconds = 90_000;

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>();

        builder.Services.AddSingleton<Context>(_ => Android.App.Application.Context);
        builder.Services.AddSingleton<ITextProvider, AndroidTextProvider>();
        builder.Services.AddSingleton<IIdleLockSettingsStore, AndroidIdleLockSettingsStore>();
        builder.Services.AddSingleton<IIdleLockDiagnosticsStore, AndroidDiagnosticsStore>();
        builder.Services.AddSingleton<IPermissionStatusProvider, AndroidPermissionStatusProvider>();
        builder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        builder.Services.AddSingleton<IMediaAppCatalog, AndroidMediaAppCatalog>();

        builder.Services.AddSingleton<ConfigViewModel>();
        builder.Services.AddSingleton<MediaAppPickerViewModel>();
        builder.Services.AddSingleton(sp => new StatusViewModel(
            sp.GetRequiredService<IIdleLockSettingsStore>(),
            sp.GetRequiredService<IIdleLockDiagnosticsStore>(),
            sp.GetRequiredService<IPermissionStatusProvider>(),
            sp.GetRequiredService<IDateTimeProvider>(),
            sp.GetRequiredService<ITextProvider>(),
            TimeSpan.FromMilliseconds(MonitoringStaleAfterMilliseconds)));

        builder.Services.AddTransient<MainPage>();

        return builder.Build();
    }
}
