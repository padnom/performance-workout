# Performance — Android app

Strength-training tracker in **C# / .NET 11 MAUI Blazor Hybrid**. It works offline and needs no hosting: the UI, the exercise catalog and the data all ship inside the APK.

Current version: **1.13.0**, Android code **20**.

## Features

- Home: activity over the last 7 days and a quick start for a free workout.
- Workout library: search by name, exercise or muscle, filters (favorites, my workouts, gym, classics, targeted), preview then start; create, import and export from the ⋯ menu.
- Personal programs with several workouts, exercise settings, and renaming your own workouts from their preview.
- Workout categories: each workout can belong to one or more categories (Legs, Upper, Back… or your own, such as "Upper + back"), set from its preview; filter by category in the library, manage them (rename, delete, add) with the pencil. Categories are personal: kept in the full backup, never in shared files.
- Favorite workouts: a star on every workout in the history and the library, and a "★ Favorites" filter; a free workout marked as favorite is saved to "My workouts".
- Create a single workout and share a workout (from the history or a program) as a file or as text, for example on WhatsApp; a received file opens directly in the app and is added to "My workouts".
- A four-workout program suited to On Air or Basic-Fit: Push, Pull, Legs and Upper, 4×10 by default and editable. Two ab exercises can be added on purpose at the end of a workout.
- JSON sharing of selected programs, and import of copies after a preview, without sharing loads or personal history.
- Loads and reps per gym, adding or removing a set during the workout, replacing/editing/reordering exercises, and custom exercises described by tags (the first muscle tag is the main muscle).
- The workout in progress is saved and resumed after an interruption.
- Compact bar at the top: workout duration, sets filled in, rest and finish.
- Discreet vibration at the end of a rest, optional and off by default.
- History, records per gym, progress charts and sets per muscle.
- Import/export of Android backups and of the old website's backups.
- Local diagnostics, exported only on request.
- In-app updates: new versions published on GitHub are detected automatically, downloaded and verified, then installed after Android asks for confirmation.
- French or English UI: follows the phone's language (French if the phone is in French, English otherwise), and can be changed in Settings → Language. Data, backups and shared files are the same whatever the language.
- Gym colors: red and black for On Air, orange for Basic-Fit, based on the current workout or the chosen gym.

RIR, total weight lifted and total time at the gym are not shown. Older data stays compatible with imports.

## Repository layout

```text
Performance.slnx      solution
src/                  Domain, Application, Infrastructure and UI (Blazor class library) projects
apps/                 Performance.Mobile: the MAUI Android host
tests/                unit, component, integration and architecture tests
tools/                release tools (APK checks, release notes, emulator smoke test)
docs/                 architecture, Android build guide and specs (docs/specs/android-migration)
samples/sessions/     sample workouts to import into the app
.github/workflows/    Android APK checks and build
outputs/              local APKs and screenshots, ignored by Git
```

The Domain, Application and Infrastructure layers do not depend on the Android host. Blazor pages, store and localization live in the `Performance.UI` class library (no MAUI); `Performance.Mobile` is the MAUI host that wires everything in `MauiProgram.cs` (back via `AddApplicationFeatures()`, front via `AddPerformanceStore()`) and holds the native adapters.

## Build and test

Requirements: .NET 11 SDK, MAUI Android workload, JDK 21 and the Android SDK with platform/build-tools 36. Android API 24 (Android 7.0) minimum.

From the repository root:

```sh
dotnet workload restore Performance.slnx
dotnet build apps/Performance.Mobile/Performance.Mobile.csproj -f net11.0-android
dotnet test tests/Performance.Application.UnitTests/Performance.Application.UnitTests.csproj -c Release
dotnet test tests/Performance.Infrastructure.UnitTests/Performance.Infrastructure.UnitTests.csproj -c Release
dotnet test tests/Performance.Infrastructure.IntegrationTests/Performance.Infrastructure.IntegrationTests.csproj -c Release
dotnet test tests/Performance.UI.UnitTests/Performance.UI.UnitTests.csproj -c Release
dotnet test tests/Performance.ReleaseTools.UnitTests/Performance.ReleaseTools.UnitTests.csproj -c Release
```

See [the architecture](docs/architecture.md) and [building, signing and testing](docs/android.md).

## Install and release

After building and checking, this version's APK is `outputs/performance-android-1.13.0.apk`. Install an update over the existing app to keep its data; uninstalling erases it.

CI checks the tests, the versions, a trimmed CoreCLR (ReadyToRun) Release APK and its launch on an emulator. Its diagnostic APK uses a throwaway key and does not update an existing install. A compatible release needs the four secrets of the current certificate in the GitHub `android-release` environment, as described in the Android guide. No private key or APK is committed.

The old React website was removed from the repository; its sources are still available [in the Git history](https://github.com/padnom/performance-workout/tree/164650f/legacy/web) (commit `164650f`). It was the reference for behaviour and for the backup format, which is still supported.
