namespace IdleLock.Core.Diagnostics;

public sealed record IdleLockDiagnostics
{
    public DateTimeOffset? LastTouchAt { get; init; }
    public DateTimeOffset? LastMonitoringHeartbeatAt { get; init; }
    public DateTimeOffset? LastLockAttemptAt { get; init; }
    public string LastLockOutcome { get; init; } = "No lock attempt has run.";
    public DateTimeOffset? LastMediaPauseAt { get; init; }
    public string LastMediaPauseOutcome { get; init; } = "No media pause decision has run.";
    public long TouchEventCount { get; init; }
    public bool MonitoringActive { get; init; }
    public bool ScreenOn { get; init; } = true;
}
