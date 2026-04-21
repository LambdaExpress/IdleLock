using Android.App;
using Android.Content;
using Android.Text;
using Android.Views;
using Android.Widget;
using IdleLock.Core.Settings;

namespace IdleLock.App;

public sealed partial class MainActivity
{
    private void RenderVideoAppBlockList()
    {
        if (_videoAppBlockListContainer is null)
        {
            return;
        }

        _videoAppBlockListContainer.RemoveAllViews();
        var packageNames = _videoAppBlockList
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (packageNames.Length == 0)
        {
            var emptyText = CreateText(GetString(Resource.String.setting_blocklist_empty), 14, MutedTextColor);
            emptyText.SetPadding(Dp(14), Dp(12), Dp(14), Dp(12));
            emptyText.Background = CreateRoundRect(SurfaceContainerLowColor, 8);
            _videoAppBlockListContainer.AddView(emptyText);
            return;
        }

        foreach (var packageName in packageNames)
        {
            _videoAppBlockListContainer.AddView(CreateBlockedAppRow(packageName), LayoutParams(bottom: 8));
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
            GetString(Resource.String.action_remove_video_app),
            () => RemoveVideoAppFromBlockList(packageName)), LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        return row;
    }

    private FrameLayout CreateAppIconView(AppDisplayInfo displayInfo)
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

    private AppDisplayInfo ResolveAppDisplayInfo(string packageName)
    {
        var packageManager = PackageManager;
        if (packageManager is null)
        {
            return new AppDisplayInfo(GetString(Resource.String.setting_blocklist_unknown_app), null);
        }

        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            var icon = packageManager.GetApplicationIcon(applicationInfo);
            return new AppDisplayInfo(
                string.IsNullOrWhiteSpace(label) ? GetString(Resource.String.setting_blocklist_unknown_app) : label,
                icon);
        }
        catch (Exception)
        {
            return new AppDisplayInfo(GetString(Resource.String.setting_blocklist_unknown_app), null);
        }
    }

    private void RemoveVideoAppFromBlockList(string packageName)
    {
        _videoAppBlockList = _videoAppBlockList
            .Where(item => !string.Equals(
                PackageListParser.NormalizePackageName(item),
                PackageListParser.NormalizePackageName(packageName),
                StringComparison.OrdinalIgnoreCase))
            .ToArray();

        RenderVideoAppBlockList();
        TrySaveCurrentSettings(showValidationErrors: true);
        ShowMessage(GetString(Resource.String.toast_media_app_unblocked));
    }

    private void ShowMediaAppPicker()
    {
        if (_videoAppBlockListContainer is null)
        {
            return;
        }

        var selectedPackages = _videoAppBlockList
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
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
            SaveSelectedMediaApps(selectedPackages);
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

        Task.Run(LoadInstalledMediaApps).ContinueWith(loadTask =>
        {
            RunOnUiThread(() => CompleteMediaAppPickerLoad(dialog, content, selectedPackages, loadTask));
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
        ISet<string> selectedPackages,
        Task<IReadOnlyList<MediaAppInfo>> loadTask)
    {
        if (!dialog.IsShowing)
        {
            return;
        }

        var mediaApps = loadTask.Status == TaskStatus.RanToCompletion
            ? loadTask.Result
            : [];

        content.RemoveAllViews();
        var confirmButton = dialog.GetButton((int)DialogButtonType.Positive);
        if (confirmButton is not null)
        {
            confirmButton.Enabled = true;
        }

        if (mediaApps.Count == 0)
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
            RenderMediaAppPickerRows(mediaApps, selectedPackages, list, searchInput.Text);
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
        IReadOnlyList<MediaAppInfo> mediaApps,
        ISet<string> selectedPackages,
        LinearLayout list,
        string? query)
    {
        list.RemoveAllViews();
        var trimmedQuery = query?.Trim() ?? string.Empty;
        var filteredApps = string.IsNullOrWhiteSpace(trimmedQuery)
            ? mediaApps.ToArray()
            : mediaApps
                .Where(mediaApp =>
                    mediaApp.Label.Contains(trimmedQuery, StringComparison.CurrentCultureIgnoreCase) ||
                    mediaApp.PackageName.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase))
                .ToArray();

        if (filteredApps.Length == 0)
        {
            var emptyText = CreateText(GetString(Resource.String.dialog_media_apps_no_results), 14, MutedTextColor);
            emptyText.SetPadding(Dp(14), Dp(20), Dp(14), Dp(20));
            list.AddView(emptyText);
            return;
        }

        foreach (var mediaApp in filteredApps)
        {
            list.AddView(CreateMediaAppPickerRow(mediaApp, selectedPackages), LayoutParams(bottom: 8));
        }
    }

    private LinearLayout CreateMediaAppPickerRow(MediaAppInfo mediaApp, ISet<string> selectedPackages)
    {
        var normalizedPackageName = PackageListParser.NormalizePackageName(mediaApp.PackageName);
        var row = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Background = CreateRoundRect(SurfaceContainerLowColor, 8),
            Clickable = true
        };
        row.SetGravity(GravityFlags.CenterVertical);
        row.SetPadding(Dp(12), Dp(10), Dp(12), Dp(10));

        row.AddView(CreateAppIconView(new AppDisplayInfo(mediaApp.Label, mediaApp.Icon)), LayoutParams(width: Dp(44), height: Dp(44)));

        var label = CreateText(mediaApp.Label, 16, TextColor, bold: true);
        label.SetSingleLine(true);
        label.Ellipsize = TextUtils.TruncateAt.End;
        row.AddView(label, LayoutParams(left: 12, right: 8, width: 0, weight: 1));

        var checkBox = new CheckBox(this)
        {
            Checked = selectedPackages.Contains(normalizedPackageName)
        };
        row.AddView(checkBox, LayoutParams(width: ViewGroup.LayoutParams.WrapContent));

        row.Click += (_, _) =>
        {
            checkBox.Checked = !checkBox.Checked;
        };

        checkBox.CheckedChange += (_, args) =>
        {
            if (args.IsChecked)
            {
                selectedPackages.Add(normalizedPackageName);
            }
            else
            {
                selectedPackages.Remove(normalizedPackageName);
            }
        };

        return row;
    }

    private void SaveSelectedMediaApps(IReadOnlyCollection<string> selectedPackages)
    {
        var normalizedSelection = selectedPackages
            .Select(PackageListParser.NormalizePackageName)
            .Where(packageName => packageName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _videoAppBlockList = normalizedSelection;
        RenderVideoAppBlockList();
        TrySaveCurrentSettings(showValidationErrors: true);
        ShowMessage(string.Format(GetString(Resource.String.toast_media_apps_selected), normalizedSelection.Length));
    }

    private IReadOnlyList<MediaAppInfo> LoadInstalledMediaApps()
    {
        var packageManager = PackageManager;
        if (packageManager is null)
        {
            return [];
        }

        var packageNames = QueryMediaAppPackageNames(packageManager);
        return packageNames
            .Select(packageName => CreateMediaAppInfo(packageManager, packageName))
            .Where(mediaApp => mediaApp is not null)
            .Cast<MediaAppInfo>()
            .OrderBy(mediaApp => mediaApp.Label, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(mediaApp => mediaApp.PackageName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private IReadOnlyList<string> QueryMediaAppPackageNames(Android.Content.PM.PackageManager packageManager)
    {
        var packageNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var applicationInfo in packageManager.GetInstalledApplications(0))
            {
                var packageName = applicationInfo.PackageName;
                if (string.IsNullOrWhiteSpace(packageName) ||
                    packageManager.GetLaunchIntentForPackage(packageName) is null)
                {
                    continue;
                }

                packageNames.Add(PackageListParser.NormalizePackageName(packageName));
            }
        }
        catch (Exception)
        {
            // Keep intent-based discovery available if a device restricts installed app enumeration.
        }

        foreach (var intent in CreateMediaQueryIntents())
        {
            try
            {
                foreach (var resolveInfo in packageManager.QueryIntentActivities(intent, 0))
                {
                    var packageName = resolveInfo.ActivityInfo?.PackageName;
                    if (!string.IsNullOrWhiteSpace(packageName))
                    {
                        packageNames.Add(PackageListParser.NormalizePackageName(packageName));
                    }
                }
            }
            catch (Exception)
            {
                // Some OEM package managers reject broad media queries. Keep other query paths available.
            }
        }

        return packageNames
            .Where(packageName => packageName.Length > 0)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IEnumerable<Intent> CreateMediaQueryIntents()
    {
        yield return new Intent(Intent.ActionMain).AddCategory("android.intent.category.LAUNCHER");
        yield return new Intent(Intent.ActionMain).AddCategory("android.intent.category.APP_VIDEO");
        yield return new Intent(Intent.ActionMain).AddCategory("android.intent.category.APP_MUSIC");
        yield return new Intent(Intent.ActionView).SetType("video/*");
        yield return new Intent(Intent.ActionView).SetType("audio/*");
    }

    private MediaAppInfo? CreateMediaAppInfo(Android.Content.PM.PackageManager packageManager, string packageName)
    {
        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            var icon = packageManager.GetApplicationIcon(applicationInfo);
            if (string.IsNullOrWhiteSpace(label))
            {
                return null;
            }

            return new MediaAppInfo(packageName, label, icon);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
