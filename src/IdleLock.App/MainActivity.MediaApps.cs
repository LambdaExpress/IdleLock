using Android.App;
using Android.Content;
using Android.Text;
using Android.Views;
using Android.Widget;
using IdleLock.App.Infrastructure;
using IdleLock.App.Presentation;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private void RenderMediaAppBlockList(IReadOnlyList<string> packageNames)
    {
        if (_mediaAppBlockListContainer is null)
        {
            return;
        }

        _mediaAppBlockListContainer.RemoveAllViews();

        if (packageNames.Count == 0)
        {
            var emptyText = CreateText(GetString(Resource.String.setting_blocklist_empty), 14, MutedTextColor);
            emptyText.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
            emptyText.Background = CreateRoundRect(SurfaceContainerLowColor, 8);
            _mediaAppBlockListContainer.AddView(emptyText);
            return;
        }

        foreach (var packageName in packageNames)
        {
            _mediaAppBlockListContainer.AddView(CreateBlockedAppRow(packageName), LayoutParams(bottom: 8));
        }
    }

    private LinearLayout CreateBlockedAppRow(string packageName)
    {
        var displayInfo = ResolveAppDisplayInfo(packageName);
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(SurfaceContainerLowColor, 8)
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(Dp(12), Dp(10), Dp(12), Dp(10));

        row.AddView(CreateAppIconView(displayInfo), LayoutParams(width: Dp(44), height: Dp(44)));

        var label = CreateText(displayInfo.Label, 16, TextColor, bold: true);
        label.SetSingleLine(true);
        label.Ellipsize = TextUtils.TruncateAt.End;
        row.AddView(label, LayoutParams(left: 12, right: 8, width: 0, weight: 1));

        row.AddView(CreateSmallActionButton(
            GetString(Resource.String.action_remove_media_app),
            () => RemoveMediaAppFromBlockList(packageName)), LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        return row;
    }

    private FrameLayout CreateAppIconView(AndroidAppDisplayInfo displayInfo)
    {
        var iconFrame = new FrameLayout(this)
        {
            Background = CreateRoundRect(SurfaceContainerHighColor, 8)
        };

        if (displayInfo.Icon is not null)
        {
            var icon = new ImageView(this);
            icon.SetImageDrawable(displayInfo.Icon);
            icon.SetAdjustViewBounds(true);
            var iconParams = new FrameLayout.LayoutParams(Dp(32), Dp(32))
            {
                Gravity = GravityFlags.Center
            };
            iconFrame.AddView(icon, iconParams);
        }
        else
        {
            var fallbackIcon = CreateIcon(Resource.Drawable.ic_settings_24, MutedTextColor, 28);
            var iconParams = new FrameLayout.LayoutParams(Dp(28), Dp(28))
            {
                Gravity = GravityFlags.Center
            };
            iconFrame.AddView(fallbackIcon, iconParams);
        }

        return iconFrame;
    }

    private AndroidAppDisplayInfo ResolveAppDisplayInfo(string packageName)
    {
        var displayInfo = _mediaAppCatalog?.ResolveDisplayInfo(packageName);
        return displayInfo is null || string.IsNullOrWhiteSpace(displayInfo.Label)
            ? new AndroidAppDisplayInfo(GetString(Resource.String.setting_blocklist_unknown_app), null)
            : displayInfo;
    }

    private void RemoveMediaAppFromBlockList(string packageName)
    {
        if (_configViewModel is null)
        {
            return;
        }

        var result = _configViewModel.RemoveMediaApp(packageName, _timeoutInput?.Text);
        RenderConfig(result.State);
        HandleConfigEffect(result, showValidationErrors: true);
        RefreshDiagnosticsUi();
    }

    private void ShowMediaAppPicker()
    {
        if (_mediaAppBlockListContainer is null || _configViewModel is null || _mediaAppPickerViewModel is null)
        {
            return;
        }

        _mediaAppPickerViewModel.Open(_configViewModel.State.MediaAppBlockList);
        var content = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        content.SetPadding(Dp(2), Dp(8), Dp(2), Dp(4));
        content.AddView(CreateMediaAppPickerLoadingView());

        var builder = new AlertDialog.Builder(this);
        builder.SetTitle(GetString(Resource.String.dialog_select_media_apps_title));
        builder.SetView(content);
        builder.SetPositiveButton(GetString(Resource.String.action_confirm_selection), (_, _) =>
        {
            SaveSelectedMediaApps(_mediaAppPickerViewModel.SelectedPackages);
        });
        builder.SetNegativeButton(Android.Resource.String.Cancel, (_, _) => { });
        var dialog = builder.Create();
        if (dialog is null)
        {
            return;
        }

        dialog.Show();

        var confirmButton = dialog.GetButton((int)DialogButtonType.Positive);
        if (confirmButton is not null)
        {
            confirmButton.Enabled = false;
        }

        var mediaAppCatalog = _mediaAppCatalog;
        if (mediaAppCatalog is null)
        {
            return;
        }

        Task.Run(mediaAppCatalog.LoadInstalledMediaApps).ContinueWith(loadTask =>
        {
            RunOnUiThread(() => CompleteMediaAppPickerLoad(dialog, content, loadTask));
        });
    }

    private LinearLayout CreateMediaAppPickerLoadingView()
    {
        var loading = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        loading.SetGravity(GravityFlags.Center);
        loading.SetPadding(Dp(24), Dp(48), Dp(24), Dp(48));

        var progress = new ProgressBar(this)
        {
            Indeterminate = true
        };
        loading.AddView(progress, LayoutParams(width: Dp(48), height: Dp(48), bottom: 16));
        loading.AddView(CreateText(GetString(Resource.String.dialog_media_apps_loading), 15, MutedTextColor, bold: true));
        return loading;
    }

    private void CompleteMediaAppPickerLoad(
        AlertDialog dialog,
        LinearLayout content,
        Task<IReadOnlyList<AndroidMediaAppInfo>> loadTask)
    {
        if (!dialog.IsShowing || _mediaAppPickerViewModel is null)
        {
            return;
        }

        var mediaApps = loadTask.Status == TaskStatus.RanToCompletion
            ? loadTask.Result
            : [];
        var pickerState = _mediaAppPickerViewModel.LoadApps(mediaApps
            .Select(mediaApp => new MediaAppPickerApp(mediaApp.PackageName, mediaApp.Label)));

        content.RemoveAllViews();
        var confirmButton = dialog.GetButton((int)DialogButtonType.Positive);
        if (confirmButton is not null)
        {
            confirmButton.Enabled = true;
        }

        if (pickerState.IsEmpty)
        {
            var emptyText = CreateText(GetString(Resource.String.toast_no_installed_media_apps), 15, MutedTextColor, bold: true);
            emptyText.SetPadding(Dp(16), Dp(32), Dp(16), Dp(32));
            content.AddView(emptyText);
            return;
        }

        var searchInput = CreateInput(
            GetString(Resource.String.setting_media_app_search_hint),
            InputTypes.ClassText | InputTypes.TextFlagNoSuggestions,
            16,
            bold: false);
        searchInput.SetSingleLine(true);
        EnableDialogKeyboard(dialog, searchInput);
        content.AddView(searchInput, LayoutParams(bottom: 10));

        var list = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        var scrollView = new ScrollView(this);
        scrollView.AddView(list, new ScrollView.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            ViewGroup.LayoutParams.WrapContent));
        content.AddView(scrollView, LayoutParams(height: Dp(420)));

        void RenderRows()
        {
            if (_mediaAppPickerViewModel is null)
            {
                return;
            }

            RenderMediaAppPickerRows(_mediaAppPickerViewModel.UpdateQuery(searchInput.Text), list);
        }

        searchInput.TextChanged += (_, _) => RenderRows();
        RenderRows();
    }

    private void EnableDialogKeyboard(AlertDialog dialog, EditText input)
    {
        var window = dialog.Window;
        if (window is not null)
        {
            window.ClearFlags(WindowManagerFlags.AltFocusableIm);
            window.SetSoftInputMode(SoftInput.AdjustResize);
        }

        input.Focusable = true;
        input.FocusableInTouchMode = true;
        input.Click += (_, _) => ShowKeyboard(input);
        input.FocusChange += (_, args) =>
        {
            if (args.HasFocus)
            {
                ShowKeyboard(input);
            }
        };
    }

    private void RenderMediaAppPickerRows(
        MediaAppPickerUiState state,
        LinearLayout list)
    {
        list.RemoveAllViews();

        if (state.HasNoResults)
        {
            var emptyText = CreateText(GetString(Resource.String.dialog_media_apps_no_results), 14, MutedTextColor);
            emptyText.SetPadding(Dp(14), Dp(20), Dp(14), Dp(20));
            list.AddView(emptyText);
            return;
        }

        foreach (var mediaApp in state.Items)
        {
            list.AddView(CreateMediaAppPickerRow(mediaApp, list), LayoutParams(bottom: 8));
        }
    }

    private LinearLayout CreateMediaAppPickerRow(MediaAppPickerItemUiState mediaApp, LinearLayout list)
    {
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(SurfaceContainerLowColor, 8),
            Clickable = true
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(Dp(12), Dp(10), Dp(12), Dp(10));

        var displayInfo = ResolveAppDisplayInfo(mediaApp.PackageName);
        row.AddView(CreateAppIconView(new AndroidAppDisplayInfo(mediaApp.Label, displayInfo.Icon)), LayoutParams(width: Dp(44), height: Dp(44)));

        var label = CreateText(mediaApp.Label, 16, TextColor, bold: true);
        label.SetSingleLine(true);
        label.Ellipsize = TextUtils.TruncateAt.End;
        row.AddView(label, LayoutParams(left: 12, right: 8, width: 0, weight: 1));

        var checkBox = new CheckBox(this)
        {
            Checked = mediaApp.IsSelected,
            Clickable = false,
            Focusable = false
        };
        row.AddView(checkBox, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        row.Click += (_, _) =>
        {
            if (_mediaAppPickerViewModel is null)
            {
                return;
            }

            RenderMediaAppPickerRows(_mediaAppPickerViewModel.ToggleSelection(mediaApp.PackageName), list);
        };

        return row;
    }

    private void SaveSelectedMediaApps(IReadOnlyCollection<string> selectedPackages)
    {
        if (_configViewModel is null)
        {
            return;
        }

        var result = _configViewModel.SaveSelectedMediaApps(selectedPackages, _timeoutInput?.Text);
        RenderConfig(result.State);
        HandleConfigEffect(result, showValidationErrors: true);
        RefreshDiagnosticsUi();
    }

}
