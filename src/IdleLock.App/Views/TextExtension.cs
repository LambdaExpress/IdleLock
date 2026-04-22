using Microsoft.Maui.Controls.Xaml;

namespace IdleLock.App;

[ContentProperty(nameof(Key))]
public sealed class TextExtension : IMarkupExtension<string>
{
    public string Key { get; set; } = string.Empty;

    public bool Upper { get; set; }

    public string ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrWhiteSpace(Key))
        {
            return string.Empty;
        }

        var context = Android.App.Application.Context;
        var resourceId = context.Resources?.GetIdentifier(Key, "string", context.PackageName) ?? 0;
        var value = resourceId == 0 ? Key : context.GetString(resourceId) ?? Key;
        return Upper ? value.ToUpperInvariant() : value;
    }

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider)
    {
        return ProvideValue(serviceProvider);
    }
}
