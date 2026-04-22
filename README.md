# IdleLock

[![.NET](https://github.com/LambdaExpress/IdleLock/actions/workflows/dotnet.yml/badge.svg)](https://github.com/LambdaExpress/IdleLock/actions/workflows/dotnet.yml)
![Version](https://img.shields.io/badge/version-1.1.0-blue)
![Platform](https://img.shields.io/badge/platform-Android%20API%2028%2B-brightgreen)

IdleLock is an Android-only .NET MAUI app that locks the screen after a configured period without touch input. It uses an Android accessibility service to observe touch interaction events, optionally pauses eligible active media sessions before locking, and shows local diagnostics for the latest monitoring, lock, media, and touch state.

The app is designed for devices that may remain unlocked while unattended. Settings and diagnostics stay on the device in private app storage.

## Why IdleLock Is Useful

- Locks the screen after screen-on idle time, with a configurable timeout from 1 to 120 minutes.
- Requires an explicit permission disclosure before automatic actions can be enabled.
- Uses Android accessibility access for touch idle detection and `GLOBAL_ACTION_LOCK_SCREEN` for the lock action.
- Optionally pauses active media sessions before locking when notification listener access is granted.
- Provides a media app blacklist so selected apps are not paused before locking.
- Shows status and logs for service readiness, last touch, last lock result, and last media pause decision.
- Keeps platform-independent policy, diagnostics, settings, and media-planning logic in testable .NET libraries.
- Includes English and Simplified Chinese Android resources.

## Project Structure

| Path | Purpose |
| --- | --- |
| `IdleLock.sln` | Solution entry point. |
| `src/IdleLock.Core/` | Pure `net10.0` domain library for idle policy, settings, diagnostics, activity tracking, and media pause planning. |
| `src/IdleLock.Presentation/` | `net10.0` MVVM/application-state layer with view models, UI state records, commands, text abstractions, and platform interfaces. |
| `src/IdleLock.App/` | `net10.0-android` .NET MAUI Android app with views, dependency injection, Android services, platform infrastructure, manifest entries, and resources. |
| `tests/IdleLock.Tests/` | xUnit v3 tests for Core and Presentation behavior. |
| `docs/` | Platform notes, manual verification scripts, implementation notes, and release verification guidance. |
| `.github/workflows/dotnet.yml` | CI workflow for restore, unit tests, Android build, and release APK publishing. |

## Requirements

To run the app:

- Android API 28 or later.
- A device or emulator that allows the accessibility lock-screen global action.
- Accessibility access granted to **IdleLock touch monitor**.
- Optional notification listener access granted to **IdleLock media access** for media auto-pause.

To build the project:

- .NET SDK `10.0.x`.
- .NET MAUI Android workload.
- Android SDK tooling supported by .NET MAUI, plus `adb` if you want to install a locally built APK on a device or emulator.

## Get Started

Clone the repository:

```bash
git clone https://github.com/LambdaExpress/IdleLock.git
cd IdleLock
```

Restore workloads and dependencies:

```bash
dotnet workload restore src/IdleLock.App/IdleLock.App.csproj
dotnet restore IdleLock.sln
```

Run the unit tests:

```bash
dotnet test tests/IdleLock.Tests/IdleLock.Tests.csproj -c Debug --no-restore
```

Build the Android app:

```bash
dotnet build src/IdleLock.App/IdleLock.App.csproj -c Debug -f net10.0-android --no-restore
```

## Install and Use

For a published build, download the Android APK from the repository's [GitHub Releases](https://github.com/LambdaExpress/IdleLock/releases) when a release is available.

For a local development build:

```bash
dotnet build src/IdleLock.App/IdleLock.App.csproj -c Debug -f net10.0-android
adb install -r <path-to-generated-apk>
```

The generated debug APK is written under `src/IdleLock.App/bin/Debug/net10.0-android/`.

After installing:

1. Open IdleLock.
2. Read and accept the permission disclosure.
3. Open Android accessibility settings from the app and enable **IdleLock touch monitor**.
4. Return to IdleLock, set the lock delay in minutes, and enable idle lock.
5. Optional: enable **Pause media before locking**, open notification listener settings, and grant **IdleLock media access**.
6. Optional: choose media apps for the blacklist. Blacklisted apps are excluded from pause commands.
7. Use the **Status** and **Logs** tabs to verify monitoring readiness and recent outcomes.

The step-by-step manual verification script is in [docs/manual-verification.md](docs/manual-verification.md).

## Architecture Notes

IdleLock separates portable behavior from Android infrastructure:

- `IdleLock.Core` owns rules such as timeout validation, lock readiness, monitoring scheduling, settings parsing, diagnostics outcomes, and media pause eligibility.
- `IdleLock.Presentation` converts Core state into UI-ready view models and effects without referencing Android APIs.
- `IdleLock.App` wires platform services, XAML views, Android shared preferences, accessibility service behavior, notification listener behavior, and installed-app discovery.

The accessibility service records touch interaction and screen state, schedules idle evaluations, optionally pauses eligible media sessions, and then calls Android's lock-screen global action. Devices that reject that action are reported as unsupported in diagnostics.

Media auto-pause uses Android media sessions through notification listener access. Idle locking still works without media access, but media pause is reported as unavailable.

More detail is available in:

- [docs/implementation-notes.md](docs/implementation-notes.md)
- [docs/platform-support.md](docs/platform-support.md)
- [docs/release-verification.md](docs/release-verification.md)

## Development Workflow

Use the same checks as CI before opening a pull request:

```bash
dotnet workload restore src/IdleLock.App/IdleLock.App.csproj
dotnet restore IdleLock.sln
dotnet test tests/IdleLock.Tests/IdleLock.Tests.csproj -c Debug --no-restore
dotnet build src/IdleLock.App/IdleLock.App.csproj -c Debug -f net10.0-android --no-restore
```

Keep changes aligned with the current layering:

- Keep Android APIs in `src/IdleLock.App/`.
- Keep Core and Presentation platform-independent.
- Add Core behavior tests in `tests/IdleLock.Tests/CoreBehaviorTests.cs`.
- Add Presentation view-model tests in `tests/IdleLock.Tests/PresentationViewModelTests.cs`.
- Put user-visible strings in Android resources and update both `Resources/values/strings.xml` and `Resources/values-zh-rCN/strings.xml`.
- Do not edit generated output under `bin/` or `obj/`.

Android service behavior still needs manual device or emulator verification because the test project does not reference the MAUI app. Use [docs/manual-verification.md](docs/manual-verification.md) and [docs/release-verification.md](docs/release-verification.md) for release candidates.

## Get Help

- Review [docs/platform-support.md](docs/platform-support.md) for supported Android behavior and limitations.
- Use [docs/manual-verification.md](docs/manual-verification.md) for device setup and feature checks.
- Use [docs/implementation-notes.md](docs/implementation-notes.md) for known implementation constraints.
- Open a GitHub issue for bugs, build failures, permission behavior, or device-specific lock/media problems: <https://github.com/LambdaExpress/IdleLock/issues>.

When reporting an Android behavior issue, include the Android version, device model, IdleLock version, whether accessibility access was granted, whether notification listener access was granted, and the latest lock or media result shown in the Logs tab.

## Maintainers and Contributing

IdleLock is maintained by the repository owner and contributors through GitHub issues and pull requests.

There is not yet a dedicated `CONTRIBUTING.md` file. Until one is added, keep pull requests focused, describe the user-visible behavior being changed, include tests for Core or Presentation changes when possible, and document any manual Android verification that was performed.

## License

This repository does not currently include a `LICENSE` file. Contact the repository maintainer before redistributing or reusing the code outside this project.
