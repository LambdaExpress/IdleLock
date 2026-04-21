using IdleLock.Core.Settings;

namespace IdleLock.Core.Media;

public static class MediaPausePlanner
{
    public static MediaPausePlan Plan(
        IdleLockSettings settings,
        bool mediaAccessGranted,
        IEnumerable<MediaSessionSnapshot> sessions)
    {
        if (!settings.MediaPauseEnabled)
        {
            return MediaPausePlan.Empty(MediaPausePlanKind.Disabled);
        }

        if (!mediaAccessGranted)
        {
            return MediaPausePlan.Empty(MediaPausePlanKind.MissingPermission);
        }

        var blockList = settings.MediaAppBlockList
            .Select(PackageListParser.NormalizePackageName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var eligible = sessions
            .Where(session => IsPauseEligible(session, blockList))
            .ToArray();

        return eligible.Length == 0
            ? MediaPausePlan.Empty(MediaPausePlanKind.NoEligiblePlayback)
            : new MediaPausePlan(MediaPausePlanKind.PauseEligiblePlayback, eligible);
    }

    public static bool IsPauseEligible(MediaSessionSnapshot session, IReadOnlySet<string> normalizedBlockList)
    {
        if (!session.IsPlaying)
        {
            return false;
        }

        var packageName = PackageListParser.NormalizePackageName(session.PackageName);
        return !normalizedBlockList.Contains(packageName);
    }
}

public sealed record MediaPausePlan(MediaPausePlanKind Kind, IReadOnlyList<MediaSessionSnapshot> EligibleSessions)
{
    public static MediaPausePlan Empty(MediaPausePlanKind kind)
    {
        return new MediaPausePlan(kind, []);
    }
}

public enum MediaPausePlanKind
{
    Disabled,
    MissingPermission,
    NoEligiblePlayback,
    PauseEligiblePlayback
}
