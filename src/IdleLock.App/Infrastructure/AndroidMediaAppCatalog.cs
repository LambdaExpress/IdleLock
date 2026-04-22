using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using IdleLock.App.Presentation;
using IdleLock.Core.Settings;

namespace IdleLock.App.Infrastructure;

internal sealed class AndroidMediaAppCatalog : IMediaAppCatalog
{
    private readonly Context _context;

    public AndroidMediaAppCatalog(Context context)
    {
        _context = context.ApplicationContext ?? context;
    }

    public MediaAppDisplayInfo ResolveDisplayInfo(string packageName)
    {
        var packageManager = _context.PackageManager;
        if (packageManager is null)
        {
            return new MediaAppDisplayInfo(string.Empty, null);
        }

        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            var icon = packageManager.GetApplicationIcon(applicationInfo);
            var density = _context.Resources?.DisplayMetrics?.Density ?? 1f;
            return new MediaAppDisplayInfo(label ?? string.Empty, EncodeIcon(icon, density));
        }
        catch (Exception)
        {
            return new MediaAppDisplayInfo(string.Empty, null);
        }
    }

    public IReadOnlyList<MediaAppPickerApp> LoadInstalledMediaApps()
    {
        var packageManager = _context.PackageManager;
        if (packageManager is null)
        {
            return [];
        }

        var packageNames = QueryMediaAppPackageNames(packageManager);
        var density = _context.Resources?.DisplayMetrics?.Density ?? 1f;
        return packageNames
            .Select(packageName => CreateMediaAppInfo(packageManager, packageName, density))
            .Where(mediaApp => mediaApp is not null)
            .Cast<MediaAppPickerApp>()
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

    private static MediaAppPickerApp? CreateMediaAppInfo(
        Android.Content.PM.PackageManager packageManager,
        string packageName,
        float density)
    {
        try
        {
            var applicationInfo = packageManager.GetApplicationInfo(packageName, 0);
            var label = packageManager.GetApplicationLabel(applicationInfo)?.ToString();
            if (string.IsNullOrWhiteSpace(label))
            {
                return null;
            }

            var icon = packageManager.GetApplicationIcon(applicationInfo);
            return new MediaAppPickerApp(packageName, label, EncodeIcon(icon, density));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static byte[]? EncodeIcon(Drawable? icon, float density)
    {
        if (icon is null)
        {
            return null;
        }

        var size = Math.Max(1, (int)Math.Round(48 * Math.Max(density, 1f)));
        using var bitmap = Bitmap.CreateBitmap(size, size, Bitmap.Config.Argb8888!);
        using var canvas = new Canvas(bitmap);
        icon.SetBounds(0, 0, canvas.Width, canvas.Height);
        icon.Draw(canvas);

        var pngFormat = Bitmap.CompressFormat.Png;
        if (pngFormat is null)
        {
            return null;
        }

        using var stream = new MemoryStream();
        return bitmap.Compress(pngFormat, 100, stream)
            ? stream.ToArray()
            : null;
    }
}
