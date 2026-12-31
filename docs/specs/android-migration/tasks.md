# Tasks

- [x] #1 T-01 Port offline catalog and variants from the React definitions.
- [x] #2 T-02 Implement and test workout persistence, resumption and gym separation.
- [x] #3 T-03 Replace placeholder screens with functional training/catalog/history/progress pages.
- [x] #4 T-04 Harden and test backup migration and persistence integration.
- [x] #5 T-05 Compile Android, verify rendered components and produce the installable APK.
- [x] #6 T-06 Review the final seams, record checks and delivery evidence.
- [ ] #7 T-07 Run physical-phone/WebView checks from `docs/android.md` (phone not connected).
- [x] #8 T-08 Restore the original logo in the Android launcher, splash screen and header after repository relocation.
- [x] #9 T-09 Restore automatic rest, duration selection, extension and persisted deadlines, including backup compatibility.
- [x] #10 T-10 Add recent session history during workouts and gym-specific exercise records.
- [x] #11 T-11 Isolate timer rendering, cache catalog lists and validate the optimized Release APK.
- [x] #12 T-12 Make total elapsed workout time clearly visible immediately after confirmation and on reopening, without displaying the start time.
- [x] #13 T-13 Remove RIR from workout entry, preserve existing data and produce the updated optimized APK.
- [x] #14 T-14 Restore the active week with ordered/duplicate sessions, persisted edits and explicit session start.
- [x] #15 T-15 Implement the compact week editor and classic/targeted category/variant library with inline details and integrated plus buttons.
- [x] #16 T-16 Restore separate Home navigation/dashboard, history metrics and week cards, with active-workout resume and actual route refresh.
- [x] #17 T-17 Complete session replace/edit/remove/create parity and atomic per-gym changes.
- [x] #18 T-18 Add optional native Android rest notifications and lifecycle/back handling.
- [x] #19 T-19 Split route pages, add sticky workout controls, collapsed cards and four tabs plus More.
- [x] #20 T-20 Add local diagnostics, version 1.1.0/code 2 and verified Release automation.
- [x] #21 T-21 Review and test the new seams; deliver signed Release APK with in-place emulator update proof.
- [x] #22 T-22 Restore deployed Progress overview, program/muscle bars and exercise chart; test calculations/rendering and deliver Release 1.1.1/code 3.
- [x] #23 T-23 Pin compact workout/rest controls at the top, replace cumulative tonnage with useful set metrics and verify Android scrolling/keyboard.
- [x] #24 T-24 Archive the web reference, clean generated files, refresh Android documentation and commit/push main. Closed 2026-12-13: the web app lives under `legacy/web` and the archive/cleanup commits (`1710992`, `8a67c93`) are on GitHub `main`; the October 403 no longer applies.
- [x] #25 T-25 Structure Performance.slnx, name UnitTests/IntegrationTests explicitly, mirror UI source folders and verify directly on main.
- [x] #26 T-26 Add gym-specific balanced four-session programs without modifying legacy catalog/history.
- [x] #27 T-27 Add two optional abdominal exercises with atomic manual activation and persistent duplicate prevention.
- [x] #28 T-28 Add private JSON program export/import with validated preview, semantic identity remapping and copies.
- [x] #29 T-29 Add recommended gym cards, confirmed week replacement, folded library and Android program picker/share UI.
- [x] #30 T-30 Review compatibility, run 530 .NET/11 script tests and verify signed Release 1.2.0/code 4 with emulator update/data preservation.
- [x] #31 T-31 Implement atomic personal program creation and persisted program favorites, with validation and failure tests.
- [x] #32 T-32 Add a cancelable multi-session program editor, favorites section and integrated star controls with component tests.
- [x] #33 T-33 Verify file/backup/share compatibility, review and deliver signed Release 1.2.1/code 5 with emulator update proof.
- [x] #34 T-34 Share, import and build a single session (structure only), including WhatsApp intents; release 1.3.0/code 6 (`7647311`, see `session-sharing.md`).
- [x] #35 T-35 In-app update from GitHub releases (size + SHA-256 checks, Android installer) and gym colour themes/logos (One Air red and black, Basic-Fit); CI publishes `android-v<version>` releases; release 1.4.0/code 7.
- [x] #36 T-36 Replay a finished session from history with the same exercises, order, set count, gym and last loads; finished sessions keep their name; C# release tool replaces the Python checks; release 1.5.0/code 8.
- [x] #37 T-37 Show a bilingual "Nouveautés" window once after an update, from a single `ReleaseNotes` source that also feeds the GitHub release; release 1.5.1/code 9.
- [x] #38 T-38 Switch gym and theme from the header button, including the active workout's gym; release 1.5.2/code 10.
- [x] #39 T-39 Turn Programs into a searchable session library with a ⋯ menu and hide the planned week (`programs-ux.md`); add/remove sets during a workout (`set-editing.md`); muscles from tags only (`muscle-tags.md`); release 1.6.0/code 11.
- [x] #40 T-40 Add French/English display language (phone language, Settings → Language) and clearer library variant names/descriptions; release 1.7.0/code 12.
- [x] #41 T-41 Move favorites from programs to sessions, star from History or Programs, "★ Favoris" filter, favorited free sessions saved to "Mes séances"; release 1.8.0/code 13.
- [x] #42 T-42 Rename your own sessions from "Mes séances" or your programs; release 1.9.0/code 14.
- [x] #43 T-43 Compact icon buttons across preview, history and library; favorite from the preview; short history cards; release 1.10.0/code 15.
- [x] #44 T-44 Open shared files in the app's own task instead of inside WhatsApp; release 1.10.1/code 16.
- [x] #45 T-45 Count "Cette semaine" on Home from Monday to Sunday instead of the last 7 days; release 1.10.2/code 17.
- [x] #46 T-46 Reorder exercises in a workout with ↑/↓; replacing an exercise by creating a new one keeps its position and removes the old one; release 1.11.0/code 18 (PR #1).
- [x] #47 T-47 Session categories (several per session, custom ones, library filter), exercise history in its own dialog, compact exercise card; release 1.12.0/code 19 (PR #2).
- [x] #48 T-48 Screaming clean architecture by feature (Domain/Application/Infrastructure/App), `Result`/`Maybe` as C# 15 unions, staged request builders, `PerformanceStore`, NgRx-style front store per feature, `WorkoutStateService` removed; .NET 11 / MAUI 11 on CoreCLR, minimum Android 7.0 (API 24); release 1.13.0/code 20 (PRs #6–#36).
- [x] #49 T-49 Repository layout: `dotnet/` level removed (`Performance.slnx`, `src/`, `tests/`, `tools/`, `docs/` at the root, specs under `docs/specs/`), MAUI host in `apps/Performance.Mobile`, Blazor UI in the `src/Performance.UI` Razor class library; release 1.13.1/code 21 (PR #38).
- [x] T-50 Finished exercises collapse, turn green and move above the one in progress, which is scrolled into view; release 1.14.0/code 22.

| Acceptance | Implementation | Proof |
|---|---|---|
| AC-01 | T-01 | catalog tests and embedded JSON |
| AC-02/03/04 | T-02/03 | workflow unit tests and UI behavior checks |
| AC-05 | T-03 | rendered-component tests and manual device checklist |
| AC-06 | T-04 | migration and disk persistence round-trip tests |
| AC-07 | T-05 | Android build, APK signature/package inspection |
| AC-08 | T-09 | state/UI/migration tests; emulator automatic rest, extension and reopening |
| AC-09 | T-10 | populated history and gym-record component tests; emulator modal access |
| AC-10 | T-11 | parent-render and cache invalidation tests; Release AOT package and emulator navigation |
| AC-11 | T-12 | immediate confirmed-start, reopened-duration and isolated-render component tests; Android display check |
| AC-12 | T-13 | hidden-RIR and preserved-value component test; four-column Android display check |
| AC-13 | T-14 | week state/migration/disk tests and UI addition/order/removal/start/failure tests; Android week display and reopening |
| AC-14 | T-15 | ProgramsWeekPlanTests family/category/reset, actual variant exercises, independent plus, next-variant wrap, custom program and failed-write cases; ProgramsTests confirmation; Android compact editing and detail screenshots |
| AC-15 | T-16 | HomeTests metrics/window boundaries/goal, navigation content refresh, week duplicates/confirmation, free session, resume/draft preservation, active-week editing, failed start, finish and latest gym; Android Home/Programs/Resume screenshots |
| AC-16 | T-17 | WorkoutSessionEditingTests and WorkoutEditingUiTests: replacement/duplicates/gym drafts/resize/create/cancel/failed writes; emulator editor |
| AC-17 | T-18 | RestNotificationCoordinatorTests and SettingsNotificationTests: opt-in/refusal/re-arm/extension/stale callbacks/claim/background ownership; native Android receipts in progress.md |
| AC-18 | T-19 | Separate route components, navigation/Back/free-start/collapse component tests; native modal Back and free-start search verified |
| AC-19 | T-17/20 | WorkoutTransforms, WorkoutHistoryIndex and one repository lock; diagnostics bounded/payload exclusion/export opt-in tests |
| AC-20 | T-20/21 | Release package/certificate/ABI/AOT/version verifier and emulator launch; CI distribution secrets explicitly pending |
| AC-21 | T-22 | WorkoutProgressTests, ProgressTests and native Android chart/navigation/update receipts in Progress |
| AC-22 | T-23 | WorkoutParityTests.Workout_ToolbarPrecedesCardsAndRetainsRestActions, HomeTests seven-day set metrics, SessionHistoryTests no volume; native sticky/keyboard measurements |
| Structure | T-25 | Native dotnet sln list: 8 projects; 445 unit/component cases and 3 real-file integration cases passed in Release; existing production project references unchanged |
| AC-30/31 | T-31/32 | WorkoutProgramAuthoringTests validation/cloning/nullable/delayed-save/actual concurrency; ProgramAuthoringUiTests editor/reorder/cancel/Back/failure/busy |
| AC-32 | T-31/32/33 | Persisted/stale/built-in/custom/imported favorite cases; UI stars and retained selection; ProgramAuthoringPersistenceTests native full-backup and package privacy |
| AC-33 | T-32/33 | Immediate My programs/Favorites/ProgramSharing refresh, preview/week/start/export component cases; real-file export/import copy and planned-set start |
| AC-34 | T-33 | 609 .NET/11 script checks; review-dotnet/micro PASS; signed 1.2.1/code 5 arm64/x64 AOT package and byte-identical emulator update |
| Session sharing | T-34 | SessionPackageTests, WorkoutSessionSharingTests, JsonSessionPackageCodecTests, SessionExport/ImportUiTests, IncomingShareServiceTests |
| In-app update and themes | T-35/38 | AppUpdateServiceTests, AppReleaseParserTests, GymThemeLayoutTests |
| Replay from history | T-36 | SessionHistoryTests, GymTrainingStateTests, WorkoutStateServiceTests |
| Release notes | T-37 | ReleaseNotesTests, ReleaseNotesDialogTests, ReleaseNotesCommandTests, ReleaseChecksTests |
| Library, set editing, muscle tags | T-39 | ProgramsTests, HomeTests, TrainingProgramsUiTests, WorkoutEditingUiTests, WorkoutSessionEditingTests, ExerciseMusclesTests |
| English UI and variants | T-40 | LocalizationTests, SettingsEnglishTests, WorkoutEnglishTests, ProgramLibraryVariantsTests |
| Session favorites and rename | T-41/42/43 | SessionFavoritesTests, SessionFavoritesUiTests, SessionRenameTests, SessionEditingTests, SessionHistoryTests |
| Shared-file task and calendar week | T-44/45 | ReleaseChecksTests (manifest); CalendarWeekTests, HomeTests |
| Exercise reorder and categories | T-46/47 | WorkoutSessionEditingTests, SessionCategoriesTests, TrainingProgramsUiTests, WorkoutParityTests |
