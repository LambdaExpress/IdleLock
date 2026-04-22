namespace IdleLock.App.Presentation;

internal sealed record ConfigUiState(
    bool PermissionDisclosureAccepted,
    string DisclosureText,
    bool DisclosureActionVisible,
    bool IdleLockEnabled,
    string TimeoutText,
    bool MediaPauseEnabled,
    IReadOnlyList<string> MediaAppBlockList);

internal sealed record ConfigActionResult(
    ConfigUiState State,
    bool Saved,
    ConfigUiEffect Effect,
    int SelectedMediaAppCount = 0)
{
    public static ConfigActionResult NoEffect(ConfigUiState state, bool saved = false)
    {
        return new ConfigActionResult(state, saved, ConfigUiEffect.None);
    }

    public static ConfigActionResult WithEffect(
        ConfigUiState state,
        ConfigUiEffect effect,
        bool saved = false,
        int selectedMediaAppCount = 0)
    {
        return new ConfigActionResult(state, saved, effect, selectedMediaAppCount);
    }
}

internal enum ConfigUiEffect
{
    None,
    AccessibilityRequired,
    DisclosureRequired,
    TimeoutNotNumber,
    TimeoutOutOfRange,
    PermissionDisclosureAccepted,
    MediaAppRemoved,
    MediaAppsSelected
}
