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

        var allowList = settings.VideoAppAllowList
            .Select(AllowListParser.NormalizePackageName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var eligible = sessions
            .Where(session => IsPauseEligible(session, allowList))
            .ToArray();

        return eligible.Length == 0
            ? MediaPausePlan.Empty(MediaPausePlanKind.NoEligiblePlayback)
            : new MediaPausePlan(MediaPausePlanKind.PauseEligiblePlayback, eligible);
    }

    public static bool IsPauseEligible(MediaSessionSnapshot session, IReadOnlySet<string> normalizedAllowList)
    {
        if (!session.IsPlaying)
        {
            return false;
        }

        var packageName = AllowListParser.NormalizePackageName(session.PackageName);
        return session.MetadataIndicatesVideo || normalizedAllowList.Contains(packageName);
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
