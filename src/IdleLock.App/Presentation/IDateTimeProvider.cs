namespace IdleLock.App.Presentation;

internal interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
