# Implementation Notes

IdleLock is implemented as a native .NET Android application targeting `net10.0-android` with `SupportedOSPlatformVersion` set to Android API 28.

Known limitations:

- Automatic locking uses `AccessibilityService.GLOBAL_ACTION_LOCK_SCREEN`. Devices or OS versions that reject this global action are reported as unsupported for automatic locking in diagnostics.
- The app cannot grant accessibility or notification listener access programmatically. Users must approve those permissions in Android settings.
- Android does not expose a universal reliable "this active session is video" flag for all media apps. IdleLock therefore pauses active media sessions by default when media pause is enabled, and uses the video app blacklist as an exclusion list for apps that should not be paused.
- OEM battery managers can stop accessibility and notification listener services. The app records monitoring state and media listener connection changes to make this visible during verification.
- The first implementation does not include a device-admin fallback. Adding it would require a separate user consent flow and deactivation path.
