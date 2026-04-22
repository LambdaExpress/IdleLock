namespace IdleLock.App.Presentation;

internal interface IPermissionStatusProvider
{
    bool AccessibilityEnabled { get; }
    bool MediaAccessEnabled { get; }
}
