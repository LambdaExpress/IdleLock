# Platform Support

IdleLock targets Android API 28 and later through `net10.0-android`.

The first implementation uses `AccessibilityService.GLOBAL_ACTION_LOCK_SCREEN` as the lock path. Android versions or devices that do not support this accessibility global action are treated as unsupported for automatic locking in this change. Device-admin fallback is intentionally out of scope for the first implementation because it requires a separate policy grant and a different user deactivation path.

Media auto-pause uses Android media session access through notification listener permission. If the user does not grant notification listener access, idle locking can still run, but media auto-pause remains unavailable and is reported in diagnostics.
