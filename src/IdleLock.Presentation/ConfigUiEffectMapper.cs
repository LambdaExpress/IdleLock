using IdleLock.Core.Settings;

namespace IdleLock.App.Presentation;

public sealed class ConfigUiEffectMapper
{
    private readonly ITextProvider _text;

    public ConfigUiEffectMapper(ITextProvider text)
    {
        _text = text;
    }

    public UiEffect? CreateEffect(ConfigActionResult result)
    {
        return result.Effect switch
        {
            ConfigUiEffect.None => null,
            ConfigUiEffect.AccessibilityRequired => new UiEffect(
                UiEffectKind.ShowAccessibilityRequiredDialog,
                _text.Get(AppText.DialogAccessibilityRequiredMessage),
                _text.Get(AppText.DialogAccessibilityRequiredTitle)),
            ConfigUiEffect.DisclosureRequired => new UiEffect(
                UiEffectKind.ShowMessage,
                _text.Get(AppText.ErrorDisclosureRequired)),
            ConfigUiEffect.TimeoutNotNumber => new UiEffect(
                UiEffectKind.ShowMessage,
                _text.Get(AppText.ErrorTimeoutNumber)),
            ConfigUiEffect.TimeoutOutOfRange => new UiEffect(
                UiEffectKind.ShowMessage,
                _text.Format(
                    AppText.ErrorTimeoutRange,
                    IdleLockSettings.MinimumTimeoutMinutes,
                    IdleLockSettings.MaximumTimeoutMinutes)),
            ConfigUiEffect.PermissionDisclosureAccepted => new UiEffect(
                UiEffectKind.ShowMessage,
                _text.Get(AppText.ToastDisclosureAccepted)),
            ConfigUiEffect.MediaAppRemoved => new UiEffect(
                UiEffectKind.ShowMessage,
                _text.Get(AppText.ToastMediaAppUnblocked)),
            ConfigUiEffect.MediaAppsSelected => new UiEffect(
                UiEffectKind.ShowMessage,
                _text.Format(AppText.ToastMediaAppsSelected, result.SelectedMediaAppCount)),
            _ => null
        };
    }
}
