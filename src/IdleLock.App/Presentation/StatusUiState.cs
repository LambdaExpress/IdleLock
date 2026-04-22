namespace IdleLock.App.Presentation;

internal enum StatusTone
{
    Primary,
    Muted,
    Error
}

internal sealed record ProtectionUiState(
    string Title,
    string Helper,
    StatusTone Tone);

internal sealed record PermissionUiState(
    bool Enabled,
    string StatusText,
    string ActionText,
    StatusTone StatusTone,
    bool HighlightAction);

internal sealed record LogsUiState(
    string LockTime,
    string LockDetail,
    string MediaTime,
    string MediaDetail,
    string TouchTime,
    string TouchDetail);

internal sealed record StatusUiState(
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
