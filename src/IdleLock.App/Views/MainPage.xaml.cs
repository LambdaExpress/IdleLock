using System.Collections.ObjectModel;
using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class MainPage : ContentPage
{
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
        BottomNavBar.TabSelected += (_, args) => SelectTab(args.Tab);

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

    private void SelectTab(MainTab tab)
    {
        StatusContent.IsVisible = tab == MainTab.Status;
        ConfigContent.IsVisible = tab == MainTab.Config;
        LogsContent.IsVisible = tab == MainTab.Logs;

        BottomNavBar.Select(tab);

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

}

public sealed record MediaAppBlockListDisplayItem(string PackageName, string Label, byte[]? IconPng);
