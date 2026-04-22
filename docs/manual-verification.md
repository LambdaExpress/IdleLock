# Manual Verification

Use a physical Android device or emulator that supports Android API 28 or later. For release candidates, record the evidence listed in `docs/release-verification.md`.

## Accessibility and Idle Lock

1. Install and open IdleLock.
2. Confirm the settings screen shows the permission disclosure and that idle lock is off by default.
3. Accept the permission disclosure.
4. Tap the accessibility action and enable "IdleLock touch monitor" in Android settings.
5. Return to IdleLock and confirm accessibility is reported as enabled.
6. Set the timeout to 1 minute, enable idle lock, and save settings.
7. Keep the screen on and avoid touching the device for the configured timeout.
8. Confirm the device locks and the app records a successful lock attempt.
9. Unlock the device, keep the screen on, touch the screen before the timeout elapses, and confirm the lock timer resets.

## Media Auto-Pause

1. Enable "Pause video before locking".
2. Tap "Open notification listener settings" and grant access to "IdleLock media access".
3. Start playback in an app that should be excluded, then use the media app picker to add it to the blacklist.
4. Wait for idle lock to trigger and confirm the blacklisted app does not receive a pause command.
5. Remove that app from the blacklist.
6. Start video playback in that app again.
7. Wait for idle lock to trigger and confirm the app receives a pause command before the device locks.

## Revocation and Disablement

1. Disable idle lock in the app and confirm no automatic lock occurs.
2. Revoke accessibility access and confirm monitoring stops and the app reports permission required.
3. Revoke notification listener access and confirm idle lock still runs while media pause reports missing access.
