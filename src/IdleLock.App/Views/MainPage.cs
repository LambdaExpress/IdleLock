using System.Collections.ObjectModel;
using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class MainPage : ContentPage
{
    private static readonly Color ActiveNavBackground = Color.FromArgb("#00514A");
    private static readonly Color InactiveNavBackground = Colors.Transparent;
    private static readonly Color ActiveNavText = Colors.White;
    private static readonly Color InactiveNavText = Color.FromArgb("#3F4947");

    private readonly ConfigViewModel _configViewModel;
    private readonly StatusViewModel _statusViewModel;
    private readonly MediaAppPickerViewModel _pickerViewModel;
    private readonly IMediaAppCatalog _mediaAppCatalog;
    private readonly ITextProvider _text;
    private IDispatcherTimer? _refreshTimer;

    public ObservableCollection<MediaAppBlockListDisplayItem> MediaAppBlockListItems { get; } = [];

    public MainPage(
        ConfigViewModel configViewModel,
        StatusViewModel statusViewModel,
        MediaAppPickerViewModel pickerViewModel,
        IMediaAppCatalog mediaAppCatalog,
        ITextProvider text)
    {
        InitializeComponent();

        _configViewModel = configViewModel;
        _statusViewModel = statusViewModel;
        _pickerViewModel = pickerViewModel;
        _mediaAppCatalog = mediaAppCatalog;
        _text = text;

        ConfigContent.BindingContext = configViewModel;
        StatusContent.BindingContext = statusViewModel;
        LogsContent.BindingContext = statusViewModel;
        ConfigAccessibilityRow.BindingContext = statusViewModel;
        ConfigMediaRow.BindingContext = statusViewModel;

        _configViewModel.MediaAppBlockList.CollectionChanged += (_, _) => RefreshBlockListDisplayItems();
        _configViewModel.EffectRaised += OnConfigEffectRaised;
        _statusViewModel.EffectRaised += OnStatusEffectRaised;

        RefreshBlockListDisplayItems();
        SelectTab(MainTab.Config);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _configViewModel.Refresh();
        _statusViewModel.Refresh();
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
        timer.Tick += (_, _) => _statusViewModel.Refresh();
        return timer;
    }

    private void OnStatusTabTapped(object? sender, TappedEventArgs e)
    {
        SelectTab(MainTab.Status);
    }

    private void OnConfigTabTapped(object? sender, TappedEventArgs e)
    {
        SelectTab(MainTab.Config);
    }

    private void OnLogsTabTapped(object? sender, TappedEventArgs e)
    {
        SelectTab(MainTab.Logs);
    }

    private void SelectTab(MainTab tab)
    {
        StatusContent.IsVisible = tab == MainTab.Status;
        ConfigContent.IsVisible = tab == MainTab.Config;
        LogsContent.IsVisible = tab == MainTab.Logs;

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

        if (tab is MainTab.Status or MainTab.Logs)
        {
            _statusViewModel.Refresh();
        }
        else
        {
            _configViewModel.Refresh();
            RefreshBlockListDisplayItems();
        }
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

    private void OnTimeoutCompleted(object? sender, EventArgs e)
    {
        _configViewModel.SaveTimeoutCommand.Execute(null);
    }

    private void OnTimeoutUnfocused(object? sender, FocusEventArgs e)
    {
        _configViewModel.SaveTimeoutCommand.Execute(null);
    }

    private async void OnConfigEffectRaised(object? sender, UiEffect effect)
    {
        switch (effect.Kind)
        {
            case UiEffectKind.ShowMessage:
                ShowToast(effect.Message);
                break;
            case UiEffectKind.ShowAccessibilityRequiredDialog:
                await DisplayAlertAsync(
                    effect.Title ?? _text.Get(AppText.DialogAccessibilityRequiredTitle),
                    effect.Message ?? _text.Get(AppText.DialogAccessibilityRequiredMessage),
                    _text.Get(AppText.ActionOk));
                Android.App.Application.Context.StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent());
                break;
            case UiEffectKind.OpenMediaAppPicker:
                await OpenMediaAppPicker();
                break;
        }
    }

    private void OnStatusEffectRaised(object? sender, UiEffect effect)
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

    private async Task OpenMediaAppPicker()
    {
        _pickerViewModel.Open(_configViewModel.MediaAppBlockListSnapshot);

        var pickerPage = new MediaAppPickerPage(_pickerViewModel);
        EventHandler<IReadOnlyList<string>>? selectionConfirmed = null;
        EventHandler? pickerDisappearing = null;
        selectionConfirmed = (_, packages) =>
        {
            DetachPickerHandlers();
            _ = ConfirmMediaSelectionAsync(packages);
        };
        pickerDisappearing = (_, _) =>
        {
            DetachPickerHandlers();
        };

        _pickerViewModel.SelectionConfirmed += selectionConfirmed;
        pickerPage.Disappearing += pickerDisappearing;
        await Navigation.PushModalAsync(pickerPage);
        _ = LoadMediaAppsAsync();

        void DetachPickerHandlers()
        {
            if (selectionConfirmed is not null)
            {
                _pickerViewModel.SelectionConfirmed -= selectionConfirmed;
            }

            if (pickerDisappearing is not null)
            {
                pickerPage.Disappearing -= pickerDisappearing;
            }
        }
    }

    private async Task ConfirmMediaSelectionAsync(IReadOnlyList<string> packages)
    {
        try
        {
            _configViewModel.SaveSelectedMediaApps(packages);
            RefreshBlockListDisplayItems();
            if (Navigation.ModalStack.Count > 0)
            {
                await Navigation.PopModalAsync();
            }
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(exception);
        }
    }

    private async Task LoadMediaAppsAsync()
    {
        try
        {
            var apps = await Task.Run(() => _mediaAppCatalog.LoadInstalledMediaApps());
            _pickerViewModel.LoadApps(apps);
        }
        catch (Exception)
        {
            _pickerViewModel.LoadApps([]);
        }
    }

    private void RefreshBlockListDisplayItems()
    {
        var items = _configViewModel.MediaAppBlockList
            .Select(CreateBlockListDisplayItem)
            .ToArray();

        MediaAppBlockListItems.Clear();
        foreach (var item in items)
        {
            MediaAppBlockListItems.Add(item);
        }
    }

    private MediaAppBlockListDisplayItem CreateBlockListDisplayItem(string packageName)
    {
        var displayInfo = _mediaAppCatalog.ResolveDisplayInfo(packageName);
        var label = string.IsNullOrWhiteSpace(displayInfo.Label)
            ? packageName
            : displayInfo.Label;

        return new MediaAppBlockListDisplayItem(packageName, label, displayInfo.IconPng);
    }

    private static void ShowToast(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        Android.Widget.Toast
            .MakeText(Android.App.Application.Context, message, Android.Widget.ToastLength.Short)
            ?.Show();
    }

    private enum MainTab
    {
        Status,
        Config,
        Logs
    }
}

public sealed record MediaAppBlockListDisplayItem(string PackageName, string Label, byte[]? IconPng);
