namespace IdleLock.Core.Media;

public sealed record MediaSessionSnapshot(
    string PackageName,
    bool IsPlaying,
    bool MetadataIndicatesVideo = false,
    string? Title = null);
