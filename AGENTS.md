# Repository Guidelines

## Agent Operating Rules

- Repository content edits must be made with `apply_patch`. Treat shell commands and other tools as read-only unless a non-content file move is explicitly required.
- Use the built-in planning tool when a plan is needed, and keep the plan current while working.
- Before implementation, build, test, Git, frontend, database, migration, or other tool-heavy work, run the configured known-pitfall preflight if that skill is available.
- User-facing agent responses for this repository should be Simplified Chinese. Code comments and repository documentation should be English.
- Only build after backend compilable source changes, such as `.cs`, `.csproj`, `.props`, `.targets`, or `.sln` edits. If the turn only changes docs, scripts, templates, static resources, or other non-compiled artifacts, no build is required.

## Project Structure & Module Organization

- `IdleLock.sln` is the solution entry point.
- `src/IdleLock.Core/` is a pure `net10.0` domain library. It owns idle-lock policy, activity tracking, settings models, media pause planning, package-list parsing, and diagnostics evaluation. Keep it Android-free.
- `src/IdleLock.Presentation/` is a `net10.0` MVVM/application-state layer under the `IdleLock.App.Presentation` root namespace. It depends on Core and defines view models, UI state records, commands, text abstractions, and platform abstraction interfaces.
- `src/IdleLock.App/` is the `net10.0-android` .NET MAUI Android app. It owns Android services, platform infrastructure, XAML views, app-level resources, Android manifest entries, dependency injection, and the app entry points.
- `tests/IdleLock.Tests/` is an xUnit v3 project targeting `net10.0`. It tests Core and Presentation behavior only; it does not reference the Android MAUI app.
- `src/IdleLock.App/Platforms/Android/Resources/` contains source Android resources, including localized strings, drawable XML icons, and the accessibility service config.
- `.github/workflows/dotnet.yml` is the CI reference: it runs on `windows-latest`, installs .NET `10.0.x`, restores MAUI workloads, restores the solution, runs unit tests, and builds the Android app.

## Build, Test, and Development Commands

Run commands from the repository root. This checkout is under `/mnt/d/...`, so use the Windows-side .NET SDK from WSL. Do not use WSL `dotnet` for restore, build, test, publish, or run work in this repository.

```bash
DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
"$DOTNET" --version
"$DOTNET" workload restore src/IdleLock.App/IdleLock.App.csproj
"$DOTNET" restore IdleLock.sln
"$DOTNET" build IdleLock.sln -c Debug --no-restore
```

Focused unit tests:

```bash
DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
"$DOTNET" test tests/IdleLock.Tests/IdleLock.Tests.csproj -c Debug
```

Android app build:

```bash
DOTNET="/mnt/c/Program Files/dotnet/dotnet.exe"
"$DOTNET" workload restore src/IdleLock.App/IdleLock.App.csproj
"$DOTNET" restore src/IdleLock.App/IdleLock.App.csproj
"$DOTNET" build src/IdleLock.App/IdleLock.App.csproj -c Debug -f net10.0-android --no-restore
"$DOTNET" build src/IdleLock.App/IdleLock.App.csproj -c Release -f net10.0-android --no-restore
```

For multi-step Windows-side .NET work, prefer a short temporary `.cmd` file in the repository root that calls `C:\Program Files\dotnet\dotnet.exe`, then delete the temporary file after the command completes. Do not use Visual Studio Developer Prompt or raw `msbuild` as the default entry point for these SDK-style projects.

There is currently no `package.json` or Node frontend project. If Node tooling is added or needed under this Windows checkout, use Windows-side tools such as `/mnt/c/Program Files/nodejs/node.exe`, `/mnt/c/Program Files/nodejs/npm.cmd`, and `/mnt/c/Program Files/nodejs/npx.cmd`; do not install dependencies with Linux WSL Node into this tree.

## Architecture

The app is an Android-only idle-lock utility. The verified target frameworks are `net10.0` for Core, Presentation, and tests, and `net10.0-android` for the MAUI app. `IdleLock.App.csproj` sets Android API 28 as `SupportedOSPlatformVersion`, `ApplicationId` to `com.idlelock.app`, and `RuntimeIdentifiers` to `android-arm64`.

Startup flow:

1. Android starts `MainActivity`, backed by `MainApplication`.
2. `MainApplication.CreateMauiApp()` calls `MauiProgram.CreateMauiApp()`.
3. `MauiProgram` registers Android infrastructure, Core-backed view models, and `MainPage` in dependency injection.
4. `App.CreateWindow()` resolves `MainPage`; `MainPage` hosts the Status, Config, and Logs views in one page with custom tab selection.

Configuration flow:

1. `MainPage.xaml` binds Config UI to `ConfigViewModel`.
2. `ConfigViewModel` validates disclosure, accessibility permission, timeout range, media pause state, and media app blacklist changes.
3. Settings are saved through `IIdleLockSettingsStore`; the Android implementation persists to private shared preferences named `idlelock.settings`.
4. Permission actions open Android accessibility and notification listener settings screens through `AndroidPermissionStatus`.

Monitoring and lock flow:

1. The user must enable `IdleLockAccessibilityService` in Android accessibility settings; the app cannot grant this permission itself.
2. On service connection, `IdleLockAccessibilityService` creates Android stores, an `AndroidMediaPauseController`, an `IdleActivityTracker`, a main-thread `Handler`, and a screen-state broadcast receiver.
3. Accessibility touch events update `IdleActivityTracker` and queue diagnostics writes. Screen on/off broadcasts update the same tracker and diagnostics state.
4. Scheduled evaluation loads settings, calls `IdleActivityTracker.Evaluate()`, and therefore uses `IdleLockPolicy` from Core.
5. When the timeout has elapsed, the service optionally pauses eligible media sessions, then calls `PerformGlobalAction(GlobalAction.LockScreen)` on Android P/API 28 or later and records the lock outcome.

Media pause flow:

1. `IdleLockNotificationListenerService` records listener connection and disconnection diagnostics.
2. `AndroidMediaPauseController` checks notification listener permission, reads active sessions from `MediaSessionManager`, converts them to `MediaSessionSnapshot`, and delegates eligibility to `MediaPausePlanner`.
3. The media app blacklist is an exclusion list: blocked packages are not paused; unblocked playing sessions are eligible.
4. `AndroidMediaAppCatalog` lists installed launchable/media apps for the picker and encodes app icons as PNG bytes for MAUI binding.

Status flow:

1. `StatusViewModel` reads settings, diagnostics, permission status, and current time.
2. `IdleLockStatusEvaluator` determines whether monitoring is fresh and which protection status should be shown.
3. `MainPage` refreshes status every second while visible.

## Coding Style & Naming Conventions

- Nullable reference types and implicit usings are enabled in all project files.
- `.editorconfig` keeps CA1416 platform compatibility analysis at warning level; guard platform-specific calls locally instead of disabling the diagnostic globally.
- Prefer sealed classes and immutable records for state, matching the existing Core and Presentation style.
- Keep Android APIs in `src/IdleLock.App/Infrastructure`, `src/IdleLock.App/Services`, or `src/IdleLock.App/Platforms/Android`. Do not introduce Android dependencies into Core or Presentation.
- Register new app services or view models in `MauiProgram.cs` rather than manually constructing them in unrelated pages.
- User-visible text should go through Android string resources and `AppText`/`ITextProvider` where possible. Update both `Resources/values/strings.xml` and `Resources/values-zh-rCN/strings.xml` for new strings.
- Preserve package-name normalization through `PackageListParser` when changing media blacklist behavior.

## Testing Guidelines

- Tests use xUnit v3 with `[Fact]`; keep new tests consistent with the existing style.
- Add or update Core tests in `tests/IdleLock.Tests/CoreBehaviorTests.cs` for idle policy, diagnostics, settings, package parsing, and media planning behavior.
- Add or update Presentation tests in `tests/IdleLock.Tests/PresentationViewModelTests.cs` for view model state, commands, and UI effects.
- Android service behavior usually needs manual verification because the test project does not reference the MAUI app.
- Manual verification requires a physical Android device or emulator on API 28 or later, with accessibility and notification listener permissions granted by the user in Android settings.

## Environment & Configuration

- No `global.json` is present. Required .NET capability is inferred from `net10.0`, `net10.0-android`, MAUI, and `Microsoft.Maui.Controls` version `10.0.20`.
- CI uses .NET `10.0.x` and runs `dotnet workload restore` for `src/IdleLock.App/IdleLock.App.csproj` before restore/build.
- Android release signing secrets for GitHub Actions are stored locally at `C:\Users\LambdaExpress\AppData\Local\IdleLock\GitHubActionsSecrets\20260422-231746\github-actions-secrets.txt`; keep this secrets file and its keystore out of Git.
- The Android manifest declares `QUERY_ALL_PACKAGES` plus media and launcher query intents for installed-app discovery.
- Accessibility configuration lives in `src/IdleLock.App/Platforms/Android/Resources/xml/accessibility_service_config.xml`.
- Settings and diagnostics are device-local shared preferences. Clearing Android app data resets saved settings, diagnostics, and permission disclosure acceptance.
- Automatic lock uses `AccessibilityService.GLOBAL_ACTION_LOCK_SCREEN`. Devices that reject that global action are reported as unsupported; no device-admin fallback exists in the current code.
- Media auto-pause depends on notification listener access. Idle locking can still run when media access is missing, but media pause is reported unavailable.

## Important Constraints & Do-Not-Edit Zones

- Do not edit generated build output under `bin/` or `obj/`.
- Do not edit IDE/user artifacts such as `.vs/`, `.vscode/`, `*.user`, or `*.binlog`.
- Root APK artifacts such as `com.idlelock.app-Signed.apk` are ignored build outputs, not source.
- `.serena/`, `.stitch/`, and `openspec/` are ignored by `.gitignore` in this checkout. Treat them as local reference or tool state unless the user explicitly asks to work there.
- `docs/` exists in this checkout but is not listed in the root `.gitignore`; do not assume documentation changes there are ignored.
- `build-release.bat` is ignored by `.gitignore`; do not treat it as the canonical build contract. Prefer the explicit Windows `dotnet.exe` commands above.
- Android XML resources under `src/IdleLock.App/Platforms/Android/Resources/` are source files and may be edited when changing app resources. Generated Android manifests, copied resources, and resource designer code under `obj/` must not be hand-edited.
