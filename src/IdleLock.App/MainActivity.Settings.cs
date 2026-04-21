using Android.App;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Settings;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private void ToggleIdleLock()
    {
        var nextEnabled = !_idleLockEnabled;
        if (nextEnabled && !AndroidPermissionStatus.IsAccessibilityServiceEnabled(this))
        {
            ShowAccessibilityRequiredDialog();
            return;
        }

        if (nextEnabled && !_permissionDisclosureAccepted)
        {
            ShowMessage(GetString(Resource.String.error_disclosure_required));
            return;
        }

        var previousEnabled = _idleLockEnabled;
        _idleLockEnabled = nextEnabled;
        ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, _idleLockEnabled);
        if (!TrySaveCurrentSettings(showValidationErrors: true))
        {
            _idleLockEnabled = previousEnabled;
            ApplyToggle(_idleLockToggleTrack, _idleLockToggleKnob, _idleLockEnabled);
        }
    }

    private void ToggleMediaPause()
    {
        var nextEnabled = !_mediaPauseEnabled;
        if (nextEnabled && !_permissionDisclosureAccepted)
        {
            ShowMessage(GetString(Resource.String.error_disclosure_required));
            return;
        }

        var previousEnabled = _mediaPauseEnabled;
        _mediaPauseEnabled = nextEnabled;
        ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, _mediaPauseEnabled);
        if (!TrySaveCurrentSettings(showValidationErrors: true))
        {
            _mediaPauseEnabled = previousEnabled;
            ApplyToggle(_mediaPauseToggleTrack, _mediaPauseToggleKnob, _mediaPauseEnabled);
        }
    }

    private void AcceptPermissionDisclosure()
    {
        if (_settingsStore is null)
        {
            return;
        }

        _permissionDisclosureAccepted = true;
        var settings = _settingsStore.Load() with { PermissionDisclosureAccepted = true };
        _settingsStore.Save(settings);
        ShowMessage(GetString(Resource.String.toast_disclosure_accepted));
        RefreshUi();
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

        TrySaveCurrentSettings(showValidationErrors: false);
    }

    private bool TrySaveCurrentSettings(bool showValidationErrors)
    {
        if (_settingsStore is null)
        {
            return false;
        }

        var currentSettings = _settingsStore.Load();
        var timeoutMinutes = currentSettings.TimeoutMinutes;
        if (_timeoutInput is not null)
        {
            if (!int.TryParse(_timeoutInput.Text, out timeoutMinutes))
            {
                if (showValidationErrors)
                {
                    ShowMessage(GetString(Resource.String.error_timeout_number));
                }

                return false;
            }

            var validation = IdleLockSettings.ValidateTimeoutMinutes(timeoutMinutes);
            if (!validation.IsValid)
            {
                if (showValidationErrors)
                {
                    ShowMessage(string.Format(
                        GetString(Resource.String.error_timeout_range),
                        IdleLockSettings.MinimumTimeoutMinutes,
                        IdleLockSettings.MaximumTimeoutMinutes));
                }

                return false;
            }
        }

        if ((_idleLockEnabled || _mediaPauseEnabled) && !_permissionDisclosureAccepted)
        {
            if (showValidationErrors)
            {
                ShowMessage(GetString(Resource.String.error_disclosure_required));
            }

            return false;
        }

        var settings = currentSettings with
        {
            PermissionDisclosureAccepted = _permissionDisclosureAccepted,
            IdleLockEnabled = _idleLockEnabled,
            TimeoutMinutes = timeoutMinutes,
            MediaPauseEnabled = _mediaPauseEnabled,
            MediaAppBlockList = PackageListParser.Parse(PackageListParser.Serialize(_mediaAppBlockList))
        };

        _settingsStore.Save(settings);
        RefreshDiagnosticsUi(settings);
        return true;
    }
}
