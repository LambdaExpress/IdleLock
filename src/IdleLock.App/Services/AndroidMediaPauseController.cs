using Android.Content;
using Android.Media;
using Android.Media.Session;
using IdleLock.App.Infrastructure;
using IdleLock.Core.Diagnostics;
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
            _diagnosticsStore.RecordMediaPauseOutcome(MediaPauseOutcome.Disabled);
            return;
        }

        if (!AndroidPermissionStatus.IsNotificationListenerEnabled(_context))
        {
            _diagnosticsStore.RecordMediaPauseOutcome(MediaPauseOutcome.MissingPermission);
            return;
        }

        var manager = _context.GetSystemService(Context.MediaSessionService) as MediaSessionManager;
        if (manager is null)
        {
            _diagnosticsStore.RecordMediaPauseOutcome(MediaPauseOutcome.ManagerUnavailable);
            return;
        }

        IList<MediaController> controllers;
        try
        {
            controllers = manager.GetActiveSessions(AndroidPermissionStatus.NotificationListenerComponent);
        }
        catch (Exception ex)
        {
            _diagnosticsStore.RecordMediaPauseOutcome(MediaPauseOutcome.SessionsUnavailable(ex.Message));
            return;
        }

        var controllerMap = controllers
            .Where(controller => controller.PackageName is not null)
            .GroupBy(controller => PackageListParser.NormalizePackageName(controller.PackageName))
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);

        var snapshots = controllers.Select(CreateSnapshot).ToArray();
        var plan = MediaPausePlanner.Plan(settings, mediaAccessGranted: true, snapshots);
        if (plan.Kind != MediaPausePlanKind.PauseEligiblePlayback)
        {
            _diagnosticsStore.RecordMediaPauseOutcome(CreateOutcome(plan.Kind));
            return;
        }

        var attempted = 0;
        var failures = new List<string>();
        foreach (var session in plan.EligibleSessions)
        {
            var packageName = PackageListParser.NormalizePackageName(session.PackageName);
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

        var failureSummary = failures.Count == 0 ? null : string.Join("; ", failures);
        _diagnosticsStore.RecordMediaPauseOutcome(MediaPauseOutcome.PauseAttempted(attempted, failureSummary));
    }

    private static MediaPauseOutcome CreateOutcome(MediaPausePlanKind planKind)
    {
        return planKind switch
        {
            MediaPausePlanKind.Disabled => MediaPauseOutcome.Disabled,
            MediaPausePlanKind.MissingPermission => MediaPauseOutcome.MissingPermission,
            MediaPausePlanKind.NoEligiblePlayback => MediaPauseOutcome.NoEligiblePlayback,
            _ => MediaPauseOutcome.NoDecision
        };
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
