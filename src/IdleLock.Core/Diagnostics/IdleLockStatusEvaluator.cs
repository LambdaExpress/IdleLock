using IdleLock.Core.Settings;

namespace IdleLock.Core.Diagnostics;

public static class IdleLockStatusEvaluator
{
    public static IdleLockStatusSummary Evaluate(
        IdleLockSettings settings,
        IdleLockDiagnostics diagnostics,
        bool accessibilityEnabled,
        DateTimeOffset now,
        TimeSpan monitoringStaleAfter)
    {
        var monitoringFresh = IsMonitoringFresh(diagnostics, now, monitoringStaleAfter);
        var monitoringReady = settings.IdleLockEnabled && diagnostics.MonitoringActive && monitoringFresh;
        var protectionStatus = EvaluateProtectionStatus(settings, diagnostics, accessibilityEnabled, monitoringFresh);

        return new IdleLockStatusSummary(monitoringReady, monitoringFresh, protectionStatus);
    }

    public static bool IsMonitoringFresh(
        IdleLockDiagnostics diagnostics,
        DateTimeOffset now,
        TimeSpan monitoringStaleAfter)
    {
        if (diagnostics.LastMonitoringHeartbeatAt is null)
        {
            return false;
        }

        var elapsed = now - diagnostics.LastMonitoringHeartbeatAt.Value;
        return elapsed >= TimeSpan.Zero && elapsed <= monitoringStaleAfter;
    }

    private static ProtectionStatusKind EvaluateProtectionStatus(
        IdleLockSettings settings,
        IdleLockDiagnostics diagnostics,
        bool accessibilityEnabled,
        bool monitoringFresh)
    {
        if (!settings.PermissionDisclosureAccepted)
        {
            return ProtectionStatusKind.ReviewPermissions;
        }

        if (!settings.IdleLockEnabled)
        {
            return ProtectionStatusKind.IdleLockOff;
        }

        if (!accessibilityEnabled)
        {
            return ProtectionStatusKind.AccessibilityRequired;
        }

        if (!diagnostics.MonitoringActive || !monitoringFresh)
        {
            return ProtectionStatusKind.ServiceNotRunning;
        }

        if (diagnostics.LastLockOutcome.Code == LockOutcomeCode.ActionFailedOrUnsupported)
        {
            return ProtectionStatusKind.LockUnsupported;
        }

        if (diagnostics.LastLockOutcome.Code == LockOutcomeCode.ActionSent)
        {
            return ProtectionStatusKind.LockVerified;
        }

        return ProtectionStatusKind.MonitoringReady;
    }
}

public sealed record IdleLockStatusSummary(
    bool MonitoringReady,
    bool MonitoringFresh,
    ProtectionStatusKind ProtectionStatus);

public enum ProtectionStatusKind
{
    ReviewPermissions,
    IdleLockOff,
    AccessibilityRequired,
    ServiceNotRunning,
    LockUnsupported,
    LockVerified,
    MonitoringReady
}
