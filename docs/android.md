# Building the Android APK

The Android app is a **.NET MAUI Blazor Hybrid** app in C#. Its UI, catalog and data ship inside the app: no web hosting or server is needed to train. External links to exercise demos need Internet.

## Structure

```text
Performance.slnx
src/
  Performance.Domain/
  Performance.Application/
  Performance.Infrastructure/
  Performance.UI/
apps/
  Performance.Mobile/
    Performance.Mobile.csproj
tests/
  Performance.Application.UnitTests/
  Performance.Infrastructure.UnitTests/
  Performance.Infrastructure.IntegrationTests/
  Performance.UI.UnitTests/
  Performance.ArchitectureTests/
  Performance.ReleaseTools.UnitTests/
tools/
  Performance.ReleaseTools/
```

`Performance.Mobile` (the MAUI host) targets `net11.0-android`; `Performance.UI` is a plain `net11.0` Razor class library with the pages, store and localization. The component tests reference `Performance.UI` directly and run without starting Android; they complement the logic and persistence tests.

## Local build

Requirements: .NET 11 SDK, MAUI Android workload, JDK (21 recommended) and the Android SDK with platform and build-tools 36. The app targets phones with Android API 24 (Android 7.0) or later. From the repository root:

```bash
dotnet workload install maui-android
dotnet restore Performance.slnx
dotnet test tests/Performance.Application.UnitTests/Performance.Application.UnitTests.csproj
dotnet test tests/Performance.Infrastructure.UnitTests/Performance.Infrastructure.UnitTests.csproj
dotnet test tests/Performance.Infrastructure.IntegrationTests/Performance.Infrastructure.IntegrationTests.csproj
dotnet test tests/Performance.UI.UnitTests/Performance.UI.UnitTests.csproj
dotnet build apps/Performance.Mobile/Performance.Mobile.csproj \
  --configuration Debug \
  --framework net11.0-android \
  -p:AndroidPackageFormats=apk
```

The installable APK is `fr.padnom.performance-Signed.apk`, under `apps/Performance.Mobile/bin/Debug/net11.0-android/`. A global MSBuild setting may redirect this folder; the build log shows the actual path. Use the signed file.

`EmbedAssembliesIntoApk=true` is set in the project so the C# code is included even in Debug. Without it, Fast Deployment can produce a signed APK that crashes with `No assemblies found` when installed by hand.

Check the package, then run it on a connected device or emulator:

```bash
dotnet run --project tools/Performance.ReleaseTools -- verify-debug-apk path/to/fr.padnom.performance-Signed.apk
dotnet run --project apps/Performance.Mobile/Performance.Mobile.csproj \
  --framework net11.0-android --device emulator-5554
```

To validate a self-contained release, also install the file directly with `adb install` on a clean test device. Launching from the IDE can hide assemblies missing from the APK by deploying them separately.

## Optimized APK for local install

For navigation tests on a phone, build an optimized package:

```bash
dotnet build apps/Performance.Mobile/Performance.Mobile.csproj \
  --configuration Release \
  --framework net11.0-android \
  -p:AndroidPackageFormats=apk \
  -p:PublishTrimmed=true
```

The signed file is under `apps/Performance.Mobile/bin/Release/net11.0-android/`. The target version is **1.13.0, Android code 20**. The current local certificate is kept: use the same signing environment to install over the existing app and keep its storage. Do not uninstall to apply this update.

Release checks are written in C# in `tools/Performance.ReleaseTools` (console tool `performance-release`, tested by `tests/Performance.ReleaseTools.UnitTests`). `verify-debug-apk` is still available for the Debug format. The Release check verifies the CoreCLR runtime and the assembly store (ReadyToRun) for arm64-v8a/x86_64, the embedded UI, ZIP integrity, the Android signature, the absence of the Debug flag and that versions match:

```bash
dotnet run --project tools/Performance.ReleaseTools -- verify-release-apk \
  apps/Performance.Mobile/bin/Release/net11.0-android/fr.padnom.performance-Signed.apk \
  --project apps/Performance.Mobile/Performance.Mobile.csproj \
  --build-tools "$ANDROID_HOME/build-tools/36.0.0"
dotnet run --project tools/Performance.ReleaseTools -- smoke-android \
  apps/Performance.Mobile/bin/Release/net11.0-android/fr.padnom.performance-Signed.apk \
  --output /tmp/performance-android-smoke
```

The second check needs a connected test emulator/device. It installs with `adb install -r`, launches the APK directly, waits for the home screen to render and keeps a screenshot, the accessibility tree and the startup logs. It does not erase data but stops any running instance; use a test device. This launch check does not replace testing a full workout or measuring smoothness on a phone.

## Release in GitHub Actions

The `.github/workflows/android.yml` workflow runs the four .NET suites in **Release**, the release-check tests, then builds a **Release CoreCLR (ReadyToRun), trimmed** APK for both architectures. It checks the package and launches it on an API 36/x86_64 emulator. It runs for Android changes, pull requests, `android-v*` tags and manual runs. Launch evidence can be downloaded from the artifacts.

The verification job uses a throwaway diagnostic certificate generated on the runner, including for pull requests; it reads no secret. Its `performance-release-diagnostic-not-an-update` artifact is for tests on a test install and **cannot update the app installed on your phone**.

Update signing is a separate job, run after the checks only for an `android-v*` tag or a manual run with `distribute=true`. Configure the secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` and `ANDROID_KEY_PASSWORD` in the GitHub **android-release** environment, taken from the **certificate already used by the installed app**. Do not generate a new key for this update. Passwords stay in the environment, the temporary keystore is deleted and no key is included in the artifacts. Without these four secrets the distribution job fails explicitly; the diagnostic validation is still available.

The `performance-release-update` artifact is distributed only after checking its signature, content, version and match with the public fingerprint of the current certificate (`tools/android-signing-certificate.sha256`). A different key fails before release. That file holds no private key. The job signs the same optimized package that was already tested; it does not rebuild a different one. Protect the environment and release tags in GitHub as needed. The job then publishes the GitHub Release read by the in-app updater; nothing is published to Google Play. Locally, with no signing configuration in the project, .NET signs with the PC's debug keystore (`~/.local/share/Xamarin/Mono for Android/debug.keystore`, alias `androiddebugkey`, passwords `android`): these are the values to copy into the secrets.

The repository must be public: the in-app updater reads `releases/latest` without authentication, and a private repository answers 404. The verification job only asks for `contents: read`. Diagnostic/evidence artifacts are kept seven days, the update artifact fourteen days. Only people with access to the repository can download artifacts.

The version is declared in the project and is never rewritten automatically by a build. `verify-version` rejects any regression and requires a higher Android code for a release. In an ordinary check, an unchanged version is allowed. The distribution job compares with the previous `android-v*` tag; for a manual release, `previous_release_ref` names the last commit/tag actually released. Without an initial tag, the repository's first commit counts as the first Android version 1.0/code 1. Tag every released version to keep this reference; do not reuse code 2 for the next one.

The workflow must be pushed to run on GitHub. Local checks prove neither the CI run nor the GitHub secrets configuration.

## User data

A self-contained APK does not depend on the website's hosting, but it cannot read the PWA's isolated `localStorage` directly. The React version therefore produces a versioned JSON backup, accepted by the MAUI migration adapter. Export this file before leaving the old app, then check that the history comes back in the APK. Syncing between devices would later need a remote service (for example ASP.NET Core); a local install alone does not provide it.

## Phone test

Launch after a clean install, `dotnet run` and an offline restart were checked on an Android API 36 emulator. Tests on your own phone are still needed. Install the APK, then check:

1. In airplane mode, open the programs and explicitly start a workout.
2. Enter weight and reps; close the app completely and reopen it to find the workout again. The form no longer shows RIR, but old values are kept in the data.
3. Change gym, enter other sets, then finish: check the history and the progress per gym.
4. Import the React backup and confirm only after reading the summary.
5. Export an Android backup, then import it again and check the data.
6. Check the keyboard, the back button, scrolling and the timer during real use.
7. During a workout, enter reps: check the automatic rest, change its length, use "+30 s", close and reopen the app before it ends and check that it resumes.
8. Open the workout history during the workout, expand the sets, then close the window; check that the input and the per-gym records are kept.
9. Compare screen changes between Home, Programs, Progress, History and More with the previous APK. More gives access to Exercises and Settings. No latency measurement has been done on a phone yet.
10. As soon as the start is confirmed, check the compact "Total time" bar under the header; it must stay visible from the first scroll and with the keyboard open. The counter must resume the real duration after reopening. No start time is shown.
11. In Programs, choose Classics / Targeted, a category, then an A/B/C/D variant: its exercises show below. The "+" button on each card adds the workout to the week, even the same one twice, without starting a workout. Check "Active program / My week", move with ↑ ↓ and remove an entry with ×, close and reopen the app. "Start" in the detail asks for confirmation; tapping a workout of the week opens its preview. Imported custom programs stay under Custom. To get back the old PWA's week, import its full backup from Settings.
12. On Home, check the workouts and sets over the last seven rolling days and the week cards in the same order as Programs. Start a workout, go back to Home, then use "Resume workout": the sets and the original duration are back. Close and reopen the app; the resume link is still there. After finishing, Home updates its statistics. The counters do not count the active draft.

Uninstalling erases the app's private storage: export your data first.

**Rest-end vibration** is **optional and off by default**, in the foreground as in the background. A single 200 ms vibration is planned, with no sound or intrusive window. A silent notification brings you back to the workout. In Settings, turning it on asks for the needed permissions; there is no prompt at launch. The native reminder triggers this vibration with the screen off, and the status says whether permissions are blocked or Android may delay the reminder. On a phone, test permission granted/denied, the locked screen, going to the background, "+30 s", stop, finishing the workout and turning the setting off; check that no stale reminder or double vibration arrives. Also test Back with a window open, resuming after an interruption, the keyboard and the workout bar while scrolling. These physical tests are still to be done and are not covered by the automated launch.

During a workout, each card offers Replace, Edit and Remove; search can also create an exercise. Changes are saved before confirmation. Changing the number of sets keeps the first rows and adds empty ones; drafts and records stay separate per gym. A card can be collapsed by hand and shows a summary of its sets. Total time, rest, the set counter and Finish stay reachable while scrolling and with the keyboard open.

Progress reproduces the website's summary over the **last 28 days**: workouts, sets entered, average duration, programs completed and main muscle groups. Sets with a weight or reps are counted; RIR alone does not count. The per-exercise chart uses **the whole history at the chosen gym**, with start, change and record. Tapping a point shows its date and weight; dated values are also listed under the chart. Before two workouts, a message explains how to make the chart appear. Records at every gym are in the expandable section. No network access is needed.

The workout bar is now **compact and pinned to the top of the scroll area**, under the header: workout time, sets, Finish and rest (+30 s / stop). Total weight lifted is no longer shown: Home shows sets over seven days, History shows exercises and sets, and Progress shows weights/records and how they change. A workout's duration and its average are still available, with no total time spent at the gym.

## Programs per gym and sharing — 1.2.0

In Programs, "Your program" offers Push, Pull, Legs and Upper for One Air or Basic-Fit. Main exercises are 4×10, with editable sets, reps and rest. One Air uses the machines already mapped; Basic-Fit offers standard equipment to check at the gym you use. "Use this week" asks for confirmation before replacing the week. Older programs stay under "Other programs" and imported programs under "Custom".

The gym chosen at start adapts the recommended workouts to that gym. Changing the gym in Settings does not change a workout in progress. Older weeks and custom workouts are kept; no weight is transferred automatically between machines or gyms.

Two optional ab exercises appear at the end of a workout: ab machine and reverse crunch at One Air, cable crunch and reverse crunch at Basic-Fit. They are offered as 2×10–15 with 60 seconds of rest, and are not counted until added on purpose. Once added, they are edited and saved like any other exercise. They are not added a second time after reopening.

"Share programs" exports the week or the checked programs as a `performance-programs` JSON, version 1, with exercise definitions and instructions. The file excludes history, personal weights, the workout in progress, settings and diagnostics. Android lets you pick a destination or a sharing app. Import shows a preview, then adds copies after confirmation, without replacing existing data. An exercise with the same id but a different definition gets a new id.

The full backup in Settings stays separate and keeps its role of saving or migrating personal data. Program sharing files are imported from Programs.

## Creation and favorites — 1.2.1

In Programs, "Create a program" opens a local draft: name, description, gym and workouts. Add exercises from search, then set sets, reps and rest. Workouts and exercises can be moved or removed before saving. Cancel or Back closes the draft without changing data; a write error keeps the input so you can retry.

Created programs appear under "My programs". Their workouts have the same preview, start and add-to-week actions. JSON sharing includes the needed instructions and exercise definitions.

Sharing files are limited to 1 MiB. An unusually large program can exceed this limit; export then shows an error and keeps the local data.

A star adds or removes a program from Favorites, including built-in and imported programs. "Add to favorites" in the editor is saved with the new program. Favorites are personal: kept in the full backup, they are excluded from files shared with friends.

On a phone, check creating two workouts, exercise order, the keyboard, Cancel/Back and reopening after saving. Mark a program as favorite, restart the app and check it is still there, then export/import the program on another install: it must be added as a copy without the personal favorite.

## Workout sharing — 1.3.0

A workout from the history (free workouts included) or a program workout opened before starting can be exported as a `performance-session` JSON, version 1, or shared as readable text. The file holds only the structure: exercises, order, sets, target reps, rest and gym. It excludes weights, reps done, RIR and history. From the history, the number of sets is the number actually done.

"Do this workout again" (History) restarts a finished workout with the same exercises, in the same order and with the same number of sets, through the usual start window (gym preselected to the one used). Weights are prefilled with the last performance. Finished workouts now keep their name in the history.

"Import a workout" in Programs, or opening a received `.json` file (WhatsApp, file manager), shows a preview, then adds a copy to the personal "My workouts" program, created if needed and limited to 100 workouts. "Create a workout" opens the editor for a single workout saved in the same place. A file received during a workout waits for the next visit to Programs.

On a phone, check: sending the file and the text to yourself on WhatsApp; opening the received file with the app closed then open; rejecting an arbitrary JSON with a message; starting and adding to the week a workout from "My workouts"; updating over 1.2.1 without data loss.

## Automatic update and gym theme — 1.4.0

**What's new.** On the first launch of a new version, a "What's new in version X" window summarizes the changes (written in `ReleaseNotes.cs`, so available offline). It shows only once per version and never during a workout. The same text is used as the GitHub Release description.

**Update.** At startup and when returning to the foreground (at most every 6 h), the app queries `api.github.com/repos/padnom/performance-workout/releases/latest`. If the published version is newer than the installed one, a "New version" banner offers "Update" or "Later"; Settings › Updates also allows a manual check. The APK is downloaded to the cache, its size and SHA-256 fingerprint (GitHub's `digest` field) are checked, then the Android installer opens. Android always asks for confirmation: a fully silent install is not possible outside the Play Store. On first use, Android asks to allow "Performance" to install apps; installation resumes when you come back to the app. Offline, the check fails silently. Permissions added: `INTERNET`, `REQUEST_INSTALL_PACKAGES`.

**Publishing a version.** Add the version's notes in `src/Performance.Application/AppUpdates/ReleaseNotes.cs` (without them, tests and distribution fail), bump `ApplicationDisplayVersion` and `ApplicationVersion` in `apps/Performance.Mobile/Performance.Mobile.csproj`, then push the `android-v<version>` tag (for example `android-v1.4.0`). The `distribution` job signs the APK with the existing certificate and creates the GitHub Release `performance-<version>.apk` read by the app. The tag must match the project version exactly. Without a tag: run the "Android Release APK" workflow manually with `distribute` checked; it then creates the `android-v<version>` tag and the Release on the chosen commit. Only an APK signed with the same certificate can be installed over the existing one; the diagnostic APK will not do.

**Gym theme.** The accent color follows the gym of the workout in progress, otherwise the one chosen in Settings: red and black for On Air, orange for Basic-Fit, the original green for "All". The gym's logo and name show at the top right (`wwwroot/img/gyms/`: On Air logo, "BF" monogram for Basic-Fit). The gym is displayed as "On Air"; the stored value stays `One Air` to keep data and backups compatible. Colors taken from the logos: On Air `#AE1D22` (lighter accent `#D8232A` to stay readable on black), Basic-Fit `#F37121`. Colors are CSS variables in `wwwroot/css/app.css` (`.app-shell[data-gym=…]`); adding a gym means one block of variables and one entry in `GymTheme.For`.

On a phone, check: the banner after a release is published, denying then granting the install permission, installing over 1.3.0 without data loss, no banner offline; switching One Air ↔ Basic-Fit in Settings, from the gym button at the top right (outside and during a workout) and in the workout in progress.
