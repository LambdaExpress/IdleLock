namespace IdleLock.App.Presentation;

public interface IPermissionStatusProvider
{
    bool AccessibilityEnabled { get; }

    bool MediaAccessEnabled { get; }
}

public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public interface IMediaAppCatalog
{
    MediaAppDisplayInfo ResolveDisplayInfo(string packageName);

    IReadOnlyList<MediaAppPickerApp> LoadInstalledMediaApps();
}

public sealed record MediaAppDisplayInfo(string Label, byte[]? IconPng);
