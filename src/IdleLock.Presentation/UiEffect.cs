namespace IdleLock.App.Presentation;

public enum UiEffectKind
{
    ShowMessage,
    ShowAccessibilityRequiredDialog,
    OpenAccessibilitySettings,
    OpenNotificationListenerSettings,
    OpenMediaAppPicker
}

public sealed record UiEffect(
    UiEffectKind Kind,
    string? Message = null,
    string? Title = null);
