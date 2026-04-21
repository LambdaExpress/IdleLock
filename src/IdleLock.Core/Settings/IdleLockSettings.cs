namespace IdleLock.Core.Settings;

public sealed record IdleLockSettings
{
    public const int MinimumTimeoutMinutes = 1;
    public const int MaximumTimeoutMinutes = 120;
    public const int DefaultTimeoutMinutes = 5;

    public static IdleLockSettings Defaults { get; } = new();

    public bool PermissionDisclosureAccepted { get; init; }
    public bool IdleLockEnabled { get; init; }
    public int TimeoutMinutes { get; init; } = DefaultTimeoutMinutes;
    public bool MediaPauseEnabled { get; init; }
    public IReadOnlyList<string> MediaAppBlockList { get; init; } = [];

    public static TimeoutValidation ValidateTimeoutMinutes(int timeoutMinutes)
    {
        if (timeoutMinutes < MinimumTimeoutMinutes)
        {
            return new TimeoutValidation(false, $"Timeout must be at least {MinimumTimeoutMinutes} minute.");
        }

        if (timeoutMinutes > MaximumTimeoutMinutes)
        {
            return new TimeoutValidation(false, $"Timeout must be no more than {MaximumTimeoutMinutes} minutes.");
        }

        return new TimeoutValidation(true, null);
    }

    public IdleLockSettings WithValidatedTimeout(int timeoutMinutes)
    {
        var validation = ValidateTimeoutMinutes(timeoutMinutes);
        if (!validation.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(timeoutMinutes), validation.ErrorMessage);
        }

        return this with { TimeoutMinutes = timeoutMinutes };
    }

    public IdleLockSettings WithMediaAppBlockList(string? blockListText)
    {
        return this with { MediaAppBlockList = PackageListParser.Parse(blockListText) };
    }
}

public readonly record struct TimeoutValidation(bool IsValid, string? ErrorMessage);
