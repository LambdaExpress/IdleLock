namespace IdleLock.App.Presentation;

public enum StatusTone
{
    Primary,
    Muted,
    Error
}

public sealed record ProtectionUiState(
    string Title,
    string Helper,
    StatusTone Tone);

public sealed record PermissionUiState(
    bool Enabled,
    string StatusText,
    string ActionText,
    StatusTone StatusTone,
    bool HighlightAction);

public sealed record LogsUiState(
    string LockTime,
    string LockDetail,
    string MediaTime,
    string MediaDetail,
    string TouchTime,
    string TouchDetail);

public sealed record StatusUiState(
    bool MonitoringReady,
    ProtectionUiState Protection,
    PermissionUiState AccessibilityPermission,
    PermissionUiState MediaPermission,
    string MonitoringValue,
    string HeartbeatValue,
    string ScreenValue,
    string LastTouchValue,
    string TouchCountValue,
    string LastLockValue,
    string LastMediaPauseValue,
    LogsUiState Logs);
