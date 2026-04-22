using IdleLock.App.Presentation;
using IdleLock.Core.Diagnostics;
using IdleLock.Core.Settings;
using Xunit;

namespace IdleLock.Tests;

public sealed class PresentationViewModelTests
{
    [Fact]
    public void ConfigToggleRequiresAccessibilityBeforeEnablingIdleLock()
    {
        var store = new MemorySettingsStore();
        store.Save(IdleLockSettings.Defaults with { PermissionDisclosureAccepted = true });
        var permissions = new MemoryPermissionStatusProvider { AccessibilityEnabled = false };
        var viewModel = new ConfigViewModel(store, permissions, new TestTextProvider());
        UiEffect? effect = null;
        viewModel.EffectRaised += (_, raised) => effect = raised;

        viewModel.ToggleIdleLockCommand.Execute(null);

        Assert.False(viewModel.IdleLockEnabled);
        Assert.Equal(UiEffectKind.ShowAccessibilityRequiredDialog, effect?.Kind);
        Assert.False(store.Load().IdleLockEnabled);
    }

    [Fact]
    public void ConfigTimeoutValidationEmitsSingleMessageEffect()
    {
        var store = new MemorySettingsStore();
        var viewModel = new ConfigViewModel(
            store,
            new MemoryPermissionStatusProvider { AccessibilityEnabled = true },
            new TestTextProvider());
        UiEffect? effect = null;
        viewModel.EffectRaised += (_, raised) => effect = raised;

        viewModel.TimeoutText = "0";
        viewModel.SaveTimeoutCommand.Execute(null);

        Assert.Equal(UiEffectKind.ShowMessage, effect?.Kind);
        Assert.Equal(AppText.ErrorTimeoutRange, effect?.Message);
        Assert.Equal(IdleLockSettings.Defaults.TimeoutMinutes, store.Load().TimeoutMinutes);
    }

    [Fact]
    public void StatusRefreshPublishesDiagnosticsProperties()
    {
        var now = DateTimeOffset.Parse("2026-04-22T00:00:00+00:00");
        var store = new MemorySettingsStore();
        store.Save(IdleLockSettings.Defaults with
        {
            PermissionDisclosureAccepted = true,
            IdleLockEnabled = true
        });

        var diagnosticsStore = new MemoryDiagnosticsStore(new IdleLockDiagnostics
        {
            MonitoringActive = true,
            LastMonitoringHeartbeatAt = now,
            ScreenOn = true
        });
        var viewModel = new StatusViewModel(
            store,
            diagnosticsStore,
            new MemoryPermissionStatusProvider { AccessibilityEnabled = true, MediaAccessEnabled = true },
            new FixedDateTimeProvider(now),
            new TestTextProvider(),
            TimeSpan.FromSeconds(90));

        viewModel.RefreshCommand.Execute(null);

        Assert.True(viewModel.MonitoringReady);
        Assert.Equal(AppText.StatusMonitoringReady, viewModel.ProtectionTitle);
        Assert.Equal(AppText.DiagnosticsStateActive, viewModel.MonitoringValue);
    }

    [Fact]
    public void MediaPickerFiltersAndConfirmsSelection()
    {
        var viewModel = new MediaAppPickerViewModel();
        var icon = new byte[] { 1, 2, 3 };
        IReadOnlyList<string>? confirmed = null;
        viewModel.SelectionConfirmed += (_, packages) => confirmed = packages;

        viewModel.Open(["com.initial"]);
        viewModel.LoadApps([
            new MediaAppPickerApp("com.video", "Video", icon),
            new MediaAppPickerApp("com.music", "Music")
        ]);
        viewModel.Query = "vid";
        viewModel.ToggleSelectionCommand.Execute("com.video");
        viewModel.ConfirmSelectionCommand.Execute(null);

        var item = Assert.Single(viewModel.Items);
        Assert.Equal(icon, item.IconPng);
        AssertSequence(["com.initial", "com.video"], confirmed ?? []);
    }

    private static void AssertSequence<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual)
    {
        Assert.Equal(expected, actual);
    }
}

internal sealed class TestTextProvider : ITextProvider
{
    public string Get(string key)
    {
        return key;
    }

    public string Format(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }
}

internal sealed class MemoryPermissionStatusProvider : IPermissionStatusProvider
{
    public bool AccessibilityEnabled { get; init; }

    public bool MediaAccessEnabled { get; init; }
}

internal sealed class FixedDateTimeProvider : IDateTimeProvider
{
    public FixedDateTimeProvider(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; }
}

internal sealed class MemoryDiagnosticsStore : IIdleLockDiagnosticsStore
{
    private readonly IdleLockDiagnostics _diagnostics;

    public MemoryDiagnosticsStore(IdleLockDiagnostics diagnostics)
    {
        _diagnostics = diagnostics;
    }

    public IdleLockDiagnostics Load()
    {
        return _diagnostics;
    }
}
