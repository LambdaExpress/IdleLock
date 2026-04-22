# Release Verification

IdleLock has two verification layers:

1. CI verifies the platform-independent rules, view-model behavior, and Android project compilation.
2. Manual Android verification proves the accessibility service, notification listener, lock action, and OEM background behavior on real devices.

CI is required before a release candidate is installed on devices, but it is not enough for release approval because Android does not allow reliable unit tests for `GLOBAL_ACTION_LOCK_SCREEN`, user-granted accessibility access, notification listener access, or vendor battery management behavior.

## Required CI Gate

Run the same checks as `.github/workflows/dotnet.yml`:

```bash
dotnet workload restore src/IdleLock.App/IdleLock.App.csproj
dotnet restore IdleLock.sln
dotnet test tests/IdleLock.Tests/IdleLock.Tests.csproj -c Debug --no-restore
dotnet build src/IdleLock.App/IdleLock.App.csproj -c Debug -f net10.0-android --no-restore
```

The Android build must complete with no compiler errors. Treat new `CA1416` warnings as release blockers unless the platform guard is already proven by the target framework or an explicit runtime API check.

## Required Device Matrix

Record the result for each release candidate:

| Device class | Minimum coverage | Required result |
| --- | --- | --- |
| API 28-30 device or emulator | One run | Accessibility service starts, timeout resets on touch, lock action is reported. |
| API 31+ device or emulator | One run | Accessibility service starts, timeout resets on touch, lock action is reported. |
| Physical OEM device | One run when available | Service remains alive long enough to trigger idle lock with normal battery settings. |
| Media playback app | One run | Notification listener access is granted, eligible playback is paused, blacklisted playback is skipped. |

## Manual Evidence

For each run, capture:

- Android version and device model.
- IdleLock version and build configuration.
- Whether accessibility permission was granted.
- Whether notification listener permission was granted.
- Last lock result shown in the Logs tab.
- Last media pause result shown in the Logs tab.
- Any battery-management prompt or service kill observed during the test.

Use `docs/manual-verification.md` as the step-by-step script.
