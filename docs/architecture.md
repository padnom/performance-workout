# Performance — .NET Android app

A **.NET MAUI Blazor Hybrid** app for Android, organized in layers:

- `Performance.Domain`: business models with no technical dependency;
- `Performance.Application`: ports and use cases;
- `Performance.Infrastructure`: atomic JSON persistence and the React migration;
- `Performance.UI`: Blazor class library (pages, components, store, effects, localization), references Application only;
- `Performance.Mobile` (`apps/`): the MAUI host, with `MauiProgram`, `Platforms/Android` and the Maui adapters; the only project that references Infrastructure;
- `Performance.Application.UnitTests` and `Performance.Infrastructure.UnitTests`: business logic, catalog and in-memory conversions;
- `Performance.UI.UnitTests`: pages, components and services, with bUnit for Razor components;
- `Performance.Infrastructure.IntegrationTests`: save and reopen on real temporary JSON files;
- `Performance.ArchitectureTests`: dependency direction between layers (Domain ← Application ← Infrastructure; UI never uses Infrastructure; the host uses it only in `MauiProgram.cs`).

The UI ships inside the app: the APK is self-contained, works offline and needs no hosting. The old React implementation is still available [in the Git history](https://github.com/padnom/performance-workout/tree/164650f/legacy/web).

## Requirements

- .NET 11 SDK
- MAUI Android workload (`dotnet workload install maui-android`)
- JDK and Android SDK with platform/build-tools 36; phone with Android API 24 (Android 7.0) or later

## Android build

From the repository root:

```sh
dotnet workload restore Performance.slnx
dotnet build apps/Performance.Mobile/Performance.Mobile.csproj -f net11.0-android
dotnet test tests/Performance.Application.UnitTests/Performance.Application.UnitTests.csproj
dotnet test tests/Performance.Infrastructure.UnitTests/Performance.Infrastructure.UnitTests.csproj
dotnet test tests/Performance.Infrastructure.IntegrationTests/Performance.Infrastructure.IntegrationTests.csproj
dotnet test tests/Performance.UI.UnitTests/Performance.UI.UnitTests.csproj
dotnet test tests/Performance.ArchitectureTests/Performance.ArchitectureTests.csproj
```

The **Programs**, **Exercises**, **Progress**, **History** and **Settings** pages are functional. The built-in catalog has 75 exercise ids, 11 programs and their 44 suggested variants. Sets are saved locally; an unfinished workout resumes when the app reopens. Finishing a workout keeps the sets entered at each gym.

Import accepts the old history array, the full React backup `schemaVersion: 2` and Android backups `schemaVersion: 1`. A preview and a confirmation come before the data is replaced. The Android export includes the workout in progress.

Use the React version to create a full backup before any uninstall. The APK does not read the PWA's `localStorage` directly: the transfer deliberately goes through the exported JSON file.

See [Android build and testing](android.md) for the signed APK and checks on a phone.

## Solution and test conventions

Open `Performance.slnx`: the four application projects are under `src`, the tests under `tests/UnitTests` and `tests/IntegrationTests`. Dependencies point towards Domain and Application.

Project names and namespaces follow `Performance.<Layer>.UnitTests` or `Performance.<Layer>.IntegrationTests`. Code is grouped by feature ("screaming architecture"): in `Performance.UI`, `Features/<Feature>` holds pages, components and ports (`Home`, `Workouts`, `Programs`, `Sessions`, `Exercises`, `History`, `Progress`, `Sharing`, `Settings`, `AppUpdates`), `Shared` holds the layout and navigation, `Diagnostics` the log. `Performance.Mobile` keeps `Platforms`, `Resources` (icon, splash), `wwwroot/index.html` (the BlazorWebView host page; CSS and images come from `_content/Performance.UI/`) and the Maui adapters in the matching `Features/<Feature>` folders; routed pages end with `Page`. `Performance.Infrastructure` follows the same idea (`Persistence`, `Exercises`, `Programs`, `Sessions`, `Backup`). In `Performance.Application`, `Common` holds the functional base: `Result<T>` (a C# 15 union of `Ok<T>` and `Error`) and `Maybe<T>` (a union of `Some<T>` and `None`), with `Map`, `Bind`, `Match` or a `switch` on the cases, and typed errors (`Errors`); staged request builders whose `Create()` returns a validated `Result`; and `PerformanceStore`, the only component that loads, locks, saves and notifies. A use case lives in `<Feature>/<UseCase>/` (request + pure handler), like `Sessions/RenameSession`. Each feature (`Sessions`, `Programs`, `Exercises`, `History`, `Progress`, `Workouts`, `Settings`, `Sharing`, `Backup`, `AppUpdates`) exposes an `I<Feature>Client` over the store, registered by `AddApplicationFeatures()` (`DependencyInjection.cs`): a new feature does not touch `MauiProgram` (back: `AddApplicationFeatures()`, front: `AddPerformanceStore()`, which lives in `Performance.UI`). The UI injects these clients and the store directly (the old `WorkoutStateService` bridge was removed). Namespaces follow folders and test folders mirror the sources; `Setup` holds the router used by the tests, `Localization` the cross-cutting translation tests. Test classes name their subject with `TestSubject`; integration tests end with `Test`.

`Performance.UI.UnitTests` references the `Performance.UI` class library (no source linking); test classes use `Performance.UI.UnitTests.*` namespaces. It runs without an emulator or the Android workload. WebView, permission and APK checks stay in CI and in the Android acceptance run.
