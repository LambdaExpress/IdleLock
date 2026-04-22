using System.Globalization;
using IdleLock.App.Presentation;

namespace IdleLock.App;

internal sealed class StatusToneColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            StatusTone.Error => Color.FromArgb("#BA1A1A"),
            StatusTone.Muted => Color.FromArgb("#3F4947"),
            _ => Color.FromArgb("#00514A")
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

internal sealed class BooleanMarkConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return GetText(value is true
            ? AppText.ActionSelectedMediaApp
            : AppText.ActionSelectMediaApp);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    private static string GetText(string key)
    {
        var context = Android.App.Application.Context;
        var resourceId = context.Resources?.GetIdentifier(key, "string", context.PackageName) ?? 0;
        return resourceId == 0 ? key : context.GetString(resourceId) ?? key;
    }
}

internal sealed class IconBytesToImageSourceConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not byte[] bytes || bytes.Length == 0)
        {
            return null;
        }

        return ImageSource.FromStream(() => new MemoryStream(bytes));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
