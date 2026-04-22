using Android.App;
using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;
using IdleLock.Core.Settings;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private void ToggleIdleLock()
    {
        if (_configViewModel is null)
        {
            return;
        }

        var result = _configViewModel.ToggleIdleLock(_timeoutInput?.Text);
        RenderConfig(result.State);
        HandleConfigEffect(result, showValidationErrors: true);
        RefreshDiagnosticsUi();
    }

    private void ToggleMediaPause()
    {
        if (_configViewModel is null)
        {
            return;
        }

        var result = _configViewModel.ToggleMediaPause(_timeoutInput?.Text);
        RenderConfig(result.State);
        HandleConfigEffect(result, showValidationErrors: true);
        RefreshDiagnosticsUi();
    }

    private void AcceptPermissionDisclosure()
    {
        if (_configViewModel is null)
        {
            return;
        }

        var result = _configViewModel.AcceptPermissionDisclosure();
        RenderConfig(result.State);
        HandleConfigEffect(result, showValidationErrors: true);
        RefreshDiagnosticsUi();
    }

    private void ShowAccessibilityRequiredDialog()
    {
        var builder = new AlertDialog.Builder(this);
        builder.SetTitle(GetString(Resource.String.dialog_accessibility_required_title));
        builder.SetMessage(GetString(Resource.String.dialog_accessibility_required_message));
        builder.SetPositiveButton(GetString(Resource.String.action_open_accessibility_settings), (_, _) =>
            StartActivity(AndroidPermissionStatus.CreateAccessibilitySettingsIntent()));
        builder.SetNegativeButton(Android.Resource.String.Cancel, (_, _) => { });
        builder.Show();
    }

    private void AutoSaveAfterInputChanged()
    {
        if (_isApplyingSettingsToControls)
        {
            return;
        }

        SaveCurrentConfig(showValidationErrors: false, renderConfig: false);
    }

    private bool SaveCurrentConfig(bool showValidationErrors, bool renderConfig = true)
    {
        if (_configViewModel is null)
        {
            return false;
        }

        var result = _configViewModel.UpdateTimeout(_timeoutInput?.Text);
        if (renderConfig)
        {
            RenderConfig(result.State);
        }

        HandleConfigEffect(result, showValidationErrors);
        if (result.Saved)
        {
            RefreshDiagnosticsUi();
        }

        return result.Saved;
    }

    private void HandleConfigEffect(ConfigActionResult result, bool showValidationErrors)
    {
        switch (result.Effect)
        {
            case ConfigUiEffect.None:
                break;
            case ConfigUiEffect.AccessibilityRequired:
                ShowAccessibilityRequiredDialog();
                break;
            case ConfigUiEffect.DisclosureRequired when showValidationErrors:
                ShowMessage(GetString(Resource.String.error_disclosure_required));
                break;
            case ConfigUiEffect.TimeoutNotNumber when showValidationErrors:
                ShowMessage(GetString(Resource.String.error_timeout_number));
                break;
            case ConfigUiEffect.TimeoutOutOfRange when showValidationErrors:
                ShowMessage(string.Format(
                    GetString(Resource.String.error_timeout_range),
                    IdleLockSettings.MinimumTimeoutMinutes,
                    IdleLockSettings.MaximumTimeoutMinutes));
                break;
            case ConfigUiEffect.PermissionDisclosureAccepted:
                ShowMessage(GetString(Resource.String.toast_disclosure_accepted));
                break;
            case ConfigUiEffect.MediaAppRemoved:
                ShowMessage(GetString(Resource.String.toast_media_app_unblocked));
                break;
            case ConfigUiEffect.MediaAppsSelected:
                ShowMessage(string.Format(
                    GetString(Resource.String.toast_media_apps_selected),
                    result.SelectedMediaAppCount));
                break;
        }
    }
}
