using Android.Content;
using Android.Graphics.Drawables;
using IdleLock.Core.Settings;

namespace IdleLock.App.Infrastructure;

internal sealed class AndroidMediaAppCatalog
{
    private readonly Context _context;

    public AndroidMediaAppCatalog(Context context)
    {
        _context = context.ApplicationContext ?? context;
    }

    public AndroidAppDisplayInfo ResolveDisplayInfo(string packageName)
    {
        var packageManager = _context.PackageManager;
        if (packageManager is null)
        {
            return new AndroidAppDisplayInfo(string.Empty, null);
        }

        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            var icon = packageManager.GetApplicationIcon(applicationInfo);
            return new AndroidAppDisplayInfo(label ?? string.Empty, icon);
        }
        catch (Exception)
        {
            return new AndroidAppDisplayInfo(string.Empty, null);
        }
    }

    public IReadOnlyList<AndroidMediaAppInfo> LoadInstalledMediaApps()
    {
        var packageManager = _context.PackageManager;
        if (packageManager is null)
        {
            return [];
        }

        var packageNames = QueryMediaAppPackageNames(packageManager);
        return packageNames
            .Select(packageName => CreateMediaAppInfo(packageManager, packageName))
            .Where(mediaApp => mediaApp is not null)
            .Cast<AndroidMediaAppInfo>()
            .OrderBy(mediaApp => mediaApp.Label, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(mediaApp => mediaApp.PackageName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IReadOnlyList<string> QueryMediaAppPackageNames(Android.Content.PM.PackageManager packageManager)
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

    private static AndroidMediaAppInfo? CreateMediaAppInfo(Android.Content.PM.PackageManager packageManager, string packageName)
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

            return new AndroidMediaAppInfo(packageName, label, icon);
        }
        catch (Exception)
        {
            return null;
        }
    }
}

internal sealed record AndroidAppDisplayInfo(string Label, Drawable? Icon);

internal sealed record AndroidMediaAppInfo(string PackageName, string Label, Drawable? Icon);
