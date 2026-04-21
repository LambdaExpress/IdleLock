namespace IdleLock.Core.Media;

public sealed record MediaSessionSnapshot(
    string PackageName,
    bool IsPlaying,
    string? Title = null);
