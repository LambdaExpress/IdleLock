using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;
using Microsoft.Maui.Controls;

namespace IdleLock.App;

public sealed partial class SettingsPage : ContentPage
{
    private readonly ConfigViewModel _viewModel;
    private readonly MediaAppPickerViewModel _pickerViewModel;
    private readonly IMediaAppCatalog _mediaAppCatalog;
    private readonly ITextProvider _text;

    public SettingsPage(
        ConfigViewModel viewModel,
        MediaAppPickerViewModel pickerViewModel,
        IMediaAppCatalog mediaAppCatalog,
        ITextProvider text)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _pickerViewModel = pickerViewModel;
        _mediaAppCatalog = mediaAppCatalog;
        _text = text;
        BindingContext = viewModel;
        viewModel.EffectRaised += OnEffectRaised;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    private void OnTimeoutCompleted(object? sender, EventArgs e)
    {
        _viewModel.SaveTimeoutCommand.Execute(null);
    }

    private void OnTimeoutUnfocused(object? sender, FocusEventArgs e)
    {
        _viewModel.SaveTimeoutCommand.Execute(null);
    }

    private async void OnEffectRaised(object? sender, UiEffect effect)
    {
        switch (effect.Kind)
        {
            case UiEffectKind.ShowMessage:
                if (!string.IsNullOrWhiteSpace(effect.Message))
                {
                    await DisplayAlertAsync(_text.Get(AppText.AppName), effect.Message, _text.Get(AppText.ActionOk));
                }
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

    private async Task OpenMediaAppPicker()
    {
        _pickerViewModel.Open(_viewModel.MediaAppBlockListSnapshot);

        var pickerPage = new MediaAppPickerPage(_pickerViewModel);
        EventHandler? pickerDisappearing = null;
        void OnSelectionConfirmed(object? sender, IReadOnlyList<string> packages)
        {
            DetachPickerHandlers();
            _ = ConfirmMediaSelectionAsync(packages);
        }

        pickerDisappearing = (_, _) =>
        {
            DetachPickerHandlers();
        };

        _pickerViewModel.SelectionConfirmed += OnSelectionConfirmed;
        pickerPage.Disappearing += pickerDisappearing;
        await Navigation.PushModalAsync(pickerPage);
        _ = LoadMediaAppsAsync();

        void DetachPickerHandlers()
        {
            _pickerViewModel.SelectionConfirmed -= OnSelectionConfirmed;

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
            _viewModel.SaveSelectedMediaApps(packages);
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
}
