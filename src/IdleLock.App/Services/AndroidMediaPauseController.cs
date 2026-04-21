using Android.Content;
using Android.Media;
using Android.Media.Session;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Media;
using IdleLock.Core.Settings;
using MediaController = Android.Media.Session.MediaController;

namespace IdleLock.App.Services;

internal sealed class AndroidMediaPauseController
{
    private readonly Context _context;
    private readonly AndroidDiagnosticsStore _diagnosticsStore;

    public AndroidMediaPauseController(Context context, AndroidDiagnosticsStore diagnosticsStore)
    {
        _context = context.ApplicationContext ?? context;
        _diagnosticsStore = diagnosticsStore;
    }

    public void PauseEligibleSessionsIfNeeded(IdleLockSettings settings)
    {
        if (!settings.MediaPauseEnabled)
        {
            _diagnosticsStore.RecordMediaPauseOutcome("Skipped because media pause is disabled.");
            return;
        }

        if (!AndroidPermissionStatus.IsNotificationListenerEnabled(_context))
        {
            _diagnosticsStore.RecordMediaPauseOutcome("Skipped because notification listener access is not granted.");
            return;
        }

        var manager = _context.GetSystemService(Context.MediaSessionService) as MediaSessionManager;
        if (manager is null)
        {
            _diagnosticsStore.RecordMediaPauseOutcome("Skipped because MediaSessionManager is unavailable.");
            return;
        }

        IList<MediaController> controllers;
        try
        {
            controllers = manager.GetActiveSessions(AndroidPermissionStatus.NotificationListenerComponent);
        }
        catch (Exception ex)
        {
            _diagnosticsStore.RecordMediaPauseOutcome($"Skipped because active media sessions could not be read: {ex.Message}");
            return;
        }

        var controllerMap = controllers
            .Where(controller => controller.PackageName is not null)
            .GroupBy(controller => AllowListParser.NormalizePackageName(controller.PackageName))
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);

        var snapshots = controllers.Select(CreateSnapshot).ToArray();
        var plan = MediaPausePlanner.Plan(settings, mediaAccessGranted: true, snapshots);
        if (plan.Kind != MediaPausePlanKind.PauseEligiblePlayback)
        {
            _diagnosticsStore.RecordMediaPauseOutcome($"No pause attempted: {plan.Kind}.");
            return;
        }

        var attempted = 0;
        var failures = new List<string>();
        foreach (var session in plan.EligibleSessions)
        {
            var packageName = AllowListParser.NormalizePackageName(session.PackageName);
            if (!controllerMap.TryGetValue(packageName, out var matchingControllers))
            {
                continue;
            }

            foreach (var controller in matchingControllers.Where(controller => IsPlaying(controller.PlaybackState)))
            {
                try
                {
                    controller.GetTransportControls()?.Pause();
                    attempted++;
                }
                catch (Exception ex)
                {
                    failures.Add($"{packageName}: {ex.Message}");
                }
            }
        }

        var outcome = failures.Count == 0
            ? $"Pause attempted for {attempted} media session(s)."
            : $"Pause attempted for {attempted} media session(s), with failures: {string.Join("; ", failures)}";
        _diagnosticsStore.RecordMediaPauseOutcome(outcome);
    }

    private static MediaSessionSnapshot CreateSnapshot(MediaController controller)
    {
        var title = controller.Metadata?.GetString(MediaMetadata.MetadataKeyTitle);
        return new MediaSessionSnapshot(
            controller.PackageName ?? string.Empty,
            IsPlaying(controller.PlaybackState),
            MetadataIndicatesVideo: false,
            title);
    }

    private static bool IsPlaying(PlaybackState? playbackState)
    {
        return playbackState is not null &&
            playbackState.State == PlaybackStateCode.Playing;
    }
}
