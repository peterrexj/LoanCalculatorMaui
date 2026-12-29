# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

> **Known weaknesses are catalogued in [`TECH-DEBT.md`](TECH-DEBT.md)** — read it before changing
> cross-tab data flow, the numeric entry fields, or anything touching Syncfusion. It also lists the
> two **release blockers** (the premium override, and exposed credentials). This file describes how
> things work; that one records where the design is knowingly weak and why.

> **Reference implementation.** The sibling app at
> `/Users/josephpe/Dev/Git/peterrexj/new/WikiExtractor/src/Maui` is the canonical reference for
> patterns used here. When asked to add or fix something that "we already solved in the other
> repo", look there first.

---

## Build & Run Commands

All commands run from `src/LoanCalculator/` unless noted.

> **Do not build or run the app unless the user explicitly asks.** Builds here are slow
> (MAUI multi-target) and the user typically builds/runs themselves. After making code
> changes, stop and report what changed — do not kick off `dotnet build`, `dotnet run`,
> `run-ios.sh`, `run-android.ps1`, or deploy to a simulator/emulator on your own. Only do so
> when the user says to build, run, test, or deploy.

### Build

```bash
dotnet build LoanCalculatorMaui.csproj -f net10.0-ios27.2 -c Debug
dotnet build LoanCalculatorMaui.csproj -f net10.0-android36.0 -c Debug
dotnet build LoanCalculatorMaui.csproj -f net10.0-maccatalyst -c Debug
```

### Run on iOS Simulator

```bash
./run-ios.sh                          # iPhone 18 Pro (default)
./run-ios.sh --ipad                   # iPad Pro 13-inch (M5)
./run-ios.sh --device "iPad mini (A17 Pro)"
```

The script builds, installs to the simulator, launches with `--console-pty`, and filters log output to app-relevant lines only. `Console.WriteLine` output appears in the terminal.

### Run on Android

```bash
pwsh ./run-android.ps1                # Medium_Phone_API_36.1
pwsh ./run-android.ps1 -Tablet
pwsh ./run-android.ps1 -Avd <name>
```

### Run Tests

```bash
dotnet test src/Tests/LoanCalculator.UnitTests/LoanCalculator.UnitTests.csproj
```

Unit tests need no device. Active coverage: stamp duty bracket calculations, theme XAML key consistency.

### Run UI Tests (Appium — drives a real simulator/emulator)

```bash
cd src/Tests/LoanCalculator.UITests
npm install && npm run drivers          # first time only
./run-uitests.sh --ios  --no-build --filter "TestCategory=Smoke"
./run-uitests.sh --android --no-build --filter "TestCategory=Smoke"
```

Both `run-uitests.sh` and `run-uitests-parallel.sh` are macOS zsh scripts. From Windows, use the
Android-only PowerShell ports instead — `run-uitests-windows-android.ps1` and
`run-uitests-parallel-windows-android.ps1`, same directory, same flags in `-PascalCase` form (e.g.
`-NoBuild`, `-Filter`). There is no Windows path for the iOS half; iOS simulators don't exist there.
See [`USEFUL-COMMANDS.md`](USEFUL-COMMANDS.md) for every flag combination across all four scripts.

**One C# suite drives both platforms** — tests address the UI by `AutomationId` and the
driver layer resolves it per platform. Never add platform conditionals in `Tests/`; put any
platform difference in `Infrastructure/`.

The mapping is **not symmetric**, which is the single biggest gotcha: on iOS `AutomationId`
becomes `accessibilityIdentifier` (queried as accessibility-id / `@name`), but on Android it
becomes the view's **`resource-id`**, reported package-prefixed as
`com.pj.loan.afford.calc:id/<AutomationId>`, and `contentDescription` is **not set at all**.
Querying Android by accessibility-id therefore matches nothing.

The suite is opt-in via `UITEST_PLATFORM`, so a solution-wide `dotnet test` skips it rather
than failing.

- `src/Tests/LoanCalculator.UITests/README.md` — setup, running, architecture, writing a test
- `src/Tests/LoanCalculator.UITests/TEST-CASES.md` — every test case: objective, steps, expected
  result, how to run it alone on each platform, and what to check when it fails
- `src/Tests/LoanCalculator.UITests/TROUBLESHOOTING.md` — **read this before debugging a
  failure**; it is organised by symptom and covers the traps that have really cost time here

Two things to know before touching it:

- **The run script installs the app, not Appium.** The driver gets only a bundle id. If
  Appium owns installation, `noReset` beats `enforceAppInstall` and it silently tests the
  previously installed build — which presents as a broken locator.
- **Adding a test usually means adding an `AutomationId` to XAML first.** Convention is
  `<Page><Thing><Role>`, e.g. `BudgetIncomeSaveButton`, `WhatIfRateDeltaPlus`. Shell tabs
  have no `AutomationId` and are matched by title in `Pages/ShellTabs.cs`.
- **A test that still fails after you fixed the bug it reports is usually a stale build.**
  `--no-build` tests whatever was built last, so a fix that is not in that build fails as *the
  very bug it fixes* — and the assertion message, written to describe that bug, reads as proof
  the fix did not work. Compare mtimes before re-diagnosing anything:
  ```bash
  stat -f '%Sm %N' -t '%F %T' src/LoanCalculator/bin/Debug/net10.0-android36.0/*-Signed.apk
  stat -f '%Sm %N' -t '%F %T' <the file you changed>
  ```
  If the APK is older, the run proved nothing — the fix is *untested*, not disproven. The script
  warns about this for XAML and C#, but heed it: it has cost real time here twice.
- **"No visible element with AutomationId X" often means a broken *binding*, not a missing id.**
  A `Label` whose binding path does not resolve renders the empty string, lays out at zero height,
  and is therefore not *visible* — so iOS reports it as absent and the message sends you to the
  one attribute that is actually correct. MAUI does not warn on an unresolved path.
  **The specific way this gets written:** copying the element's own `AutomationId` into its
  `Binding` path. They are different namespaces that look interchangeable
  (`AutomationId="WhatIfScenarioRateChangeDelta"` alongside the real property
  `RateChangeMonthlyDiff`), and the two sit on adjacent lines.
  Before touching the markup, check the path exists:
  ```bash
  grep -E "public [A-Za-z<>?]+ <PropertyName>\b" <the ViewModel>.cs
  ```
  Two things make this cheap to prevent: the What If outcome properties all default to a dash
  placeholder rather than `""`, which keeps the row findable before anything is calculated, and
  asserting on the *figure* rather than the element's mere existence is what catches it at all.
  Note a comment mentioning a binding will trip any grep-based audit of binding paths, so write
  such comments without the literal `{Binding …}` syntax.

### Run UI Tests in parallel (sharded across devices)

```bash
cd src/Tests/LoanCalculator.UITests
./run-uitests-parallel.sh --ios              # 2 shards (default)
./run-uitests-parallel.sh --ios --shards 3
./run-uitests-parallel.sh --both             # iOS and Android concurrently
```

**Sharding is not the first lever, and 2 is the default on purpose.** A measured 41-test iOS run
took 100 minutes — but **65 of those were three failures**, because a degraded WebDriverAgent cost
240 s per wedged command (Appium's default) and each failure hit five or six of them. That budget
is now capped at 60 s (`UITEST_WDA_CONNECTION_TIMEOUT_SECONDS`), which recovers more wall clock
than 3× sharding does. The remaining ~36 min of healthy run time is what sharding attacks: ~15 min
at 2 shards.

Raise the shard count only with the host in mind. This suite's worst failure mode is
**load-sensitive** — a stressed simulator stops completing animations, which is what strands the
app on its splash — so three simulators plus three WDAs plus three Appium servers can mean *more*
flake, not just less wall clock. Pulling the other way, the degradation is cumulative (nothing
failed in the first 44 minutes of that run) and sharding cuts restarts per WDA from 41 to ~14.
Measure at 2 before going higher.

Each shard gets its own Appium port, artifacts directory, device, and `UITEST_SHARD_INDEX` — which
offsets `wdaLocalPort` (iOS) and `systemPort` (Android). **Appium requires those ports to be unique
per concurrent session**; sharing them does not error, it surfaces as random element-not-found
failures. A shard must also never share a device: budget data persists on the device and
`TestData` latches its seeding in a static, so two shards on one device corrupt each other.

Shards are whole **fixtures**, round-robined, discovered from the `[TestFixture]` classes in
`Tests/*.cs`. Note `dotnet test --list-tests` is no use for this — it prints bare method names with
no class or namespace.

### Playground (PDF generation dry-run, no device needed)

```bash
dotnet run --project src/LoanCalculator.Playground/LoanCalculator.Playground.csproj
```

---

## Project Structure

| Project | Purpose |
|---|---|
| `src/LoanCalculator/` | .NET MAUI app — views, platform services, DI wiring, shell |
| `src/LoanCalculator.Core/` | Class library — all business logic, ViewModels, models, service interfaces, PDF, theme handler |
| `src/Tests/LoanCalculator.UnitTests/` | NUnit tests targeting `LoanCalculator.Core` only |
| `src/Tests/LoanCalculator.UITests/` | Appium UI tests — one suite, runs on both iOS and Android |
| `src/LoanCalculator.Playground/` | Console sandbox for PDF generation |

Platform-specific implementations live in `src/LoanCalculator/Platforms/{Android,iOS,MacCatalyst,Windows}/`.

---

## Architecture

### Dependency Injection

DI is wired in `src/LoanCalculator/MauiProgram.cs`. Platform services are selected with `#if ANDROID / IOS / MACCATALYST / WINDOWS`. MacCatalyst reuses the iOS implementations.

In addition to constructor injection, `ServiceLocator` (in Core) is a static wrapper around `IServiceProvider` initialised in `App.xaml.cs`. It is used inside `SharedServiceCore` and Core classes where constructor injection is impractical.

All four primary ViewModels (`LoanViewModel`, `ExpenseViewModel`, `IncomeViewModel`, `SettingsViewModel`) are registered as **singletons** and shared across pages.

### ViewModel Hierarchy

```
BasePropertyChangeModel  (INotifyPropertyChanged)
  └── BaseViewModel      (IsBusy, IsPageBusy, IsActive, IsFree)
        └── ViewModelUiBase   (CurrencySymbol, ScheduleSave/FlushPendingSave 600ms debounce, isUpdating guard)
              └── ExpenseEntryViewBaseModel  (shared add/edit form fields, HasInitialized)
                    ├── LoanViewModel
                    ├── ExpenseViewModel
                    └── IncomeViewModel
```

Key conventions:
- Property setters guard with `if (!HasInitialized) return` during load and `isUpdating` for reentrancy.
- `MarkInitializationComplete()` is called after the first data load; only then do setters fire saves and recalculations.
- `ScheduleSave(() => SharedServiceCore.SaveData(this))` in trigger methods debounces disk writes. Call `FlushPendingSave(...)` in `OnDisappearing` and after explicit add/delete.

### Data Persistence

`SharedServiceCore.SaveData<T>` is fire-and-forget (`Task.Run`, no `.Wait()`). Reads are async via `SharedServiceCore.LoadDataFile<T>()`. JSON serialisation uses `System.Text.Json` with a custom `DoubleDefaultConverter`.

Platform storage paths:
- iOS/MacCatalyst: `Environment.SpecialFolder.MyDocuments`
- Android: `Environment.SpecialFolder.LocalApplicationData`
- Windows: `%LOCALAPPDATA%/LoanCalculator/`

Named JSON files: `homeloandata.json` (Loan), `incomedata.json`, `expensedata.json`, `settingsdata.json`, `namevaluedata.json`, `themeselectdata.json`.

**Un-coordinated fire-and-forget saves to the same file can corrupt it — found via `namevaluedata.json`.**
`NameValueDataService.SaveNameValueData()` queued a bare `Task.Run(async () => await
localStorage.SaveData(...))` per call, with no serialisation between calls. `SetAppLaunchDisclaimerShown()`
and `SetWizardShown()` both call it, close together by design (the wizard auto-launches ~600ms after the
disclaimer is accepted, per **Navigation & Shell**, and both get marked done in short order). Two
`File.WriteAllTextAsync` calls to the same path, overlapping, produced this on a real device:
```
{"HasShowAppLaunchDisclaimer":true,"HasShownWizard":true}}
```
— a stray trailing brace, both flags present, from the two writes interleaving. Once that bad file is on
disk, **every subsequent launch's read throws** `JsonException` while deserialising it — and that read
happens inside `PopupDisclaimerViewModel.IsPopupRequired`'s getter, evaluated the moment
`PopupDisclaimerView`'s `BindingContext` is set (i.e. as soon as `LoanView.InitializeComponent()` runs,
right after the splash hands off to `AppShell`). The exception was never caught anywhere in that chain, so
it propagated through MAUI's binding system to the native marshal boundary and crashed the app —
presenting as `System.Reflection.TargetInvocationException: Exception has been thrown by the target of
an invocation`, a reflection-wrapper message that carries **no inner-exception detail** in the crash
report, Sentry's own capture, or the console by default. The actual `JsonException` was only found by
temporarily hooking `AppDomain.CurrentDomain.FirstChanceException` in `App`'s constructor and logging
`e.Exception.ToString()` — that's the technique to reach for if a crash like this recurs: a generic
`TargetInvocationException`/`xamarin_process_managed_exception` crash with no further detail anywhere.

Fixed two ways in `NameValueDataService`: the save path now serialises concurrent writes through a
`SemaphoreSlim` so two calls queue instead of racing: and the read path now treats a parse failure
exactly like "file doesn't exist yet" — falls back to a fresh default model and overwrites the bad file,
so a device that already has a corrupted file **self-heals on the next write** instead of crashing on
every single launch forever. Any other fire-and-forget save to a *shared* file (not just this one) has
the same latent risk if two call sites can plausibly fire close together — the main `ScheduleSave`
debounce on the four primary ViewModels happens to protect against this for their own files since it
coalesces multiple triggers into one save, but nothing currently audits save paths for this generally.

**This was chased for a long time as an app-launch *hang*, not a crash, before being found** — several
runs on iOS Simulator showed a Sentry `AppHang` ("App hanging for at least 2000 ms") instead of an
outright crash, same location, same timing (immediately after `AppShell.Appearing`), and that cost real
time: a thread-pool-contention theory and an eager-`PdfGenerator`-construction theory were each
implemented and *disproved by direct on-device testing* (same symptom, unchanged) before the
`FirstChanceException` hook finally surfaced the real `JsonException`. **The hang and the crash turned
out to be two faces of the same corrupted file** — exactly which runs throw outright versus merely stall
depends on timing/thread-scheduling nuances in how the native bridge handles the exception, not on
anything deterministic. **The AppHang was still reproducing after this fix landed, with an identical
stack signature** — so whatever causes the *hang* specifically is not fully explained by this corruption
alone, and remains open. If you hit it again, don't assume it's this same bug — check for a corrupted
`namevaluedata.json` first (`cat` it in the simulator's `Documents` folder; valid JSON, not duplicate
closing braces), but keep looking if the file is clean.

### Cross-Tab Data Coordination

`SharedServiceCore` holds dirty flags (`IsIncomeDirty`, `IsExpenseDirty`, `IsLoanDirty`). `BudgetView` marks income/expense dirty at each mutation site (add/update/delete, next to the `FlushPendingSave` call), and `SettingsViewModel`'s delete helpers mark dirty after clearing a JSON file — clearing the file does not touch the caches below. First-ever load is detected with a `_hasLoadedOnce` flag per view.

**`LoanViewModel.HasIncomeExpensesRecorded` is a cached flag, not a computed property**, and `IsAffordabilityAvailable` gates on it while `MonthlySurplus` gates on that in turn. So **every page that reads affordability must refresh it on appearing** — not just the Loan page:

- `LoanViewModel.RefreshIncomeExpenseSummariesAsync(income, expense)` is the single shared implementation. It re-points `IncomeSummary`/`ExpenseSummary` and recomputes the flag, and deliberately **does not** clear the dirty flags so one tab's refresh cannot rob another of the notification pass it still needs.
- `LoanView.OnAppearing` calls it via `RefreshCrossTabSummaries()`, then clears the flags and fires its notification pass.
- `WhatIfView.OnAppearing` calls it before `SetLoanViewModel()` (which triggers `Recalculate()`), because the affordability stress test reads `IsAffordabilityAvailable`/`MonthlySurplus`. Without this, going Budget → What If computed the stress test from a stale cache in *both* directions: the unlock prompt after income/expenses were added, stale results after they were deleted.

**Who owns the data, and why the read order matters.** `BudgetViewModel.Income`/`.Expense` are **its own instances**, not the DI singletons that `LoanView`/`WhatIfView` inject (whose pages are commented out of the shell, so they are never initialised). The Budget copies are what the user actually edits, so `RefreshIncomeExpenseSummariesAsync` reads them in this order:

1. `BudgetViewModel.Income`/`.Expense` when `HasInitialized` — the authoritative in-memory copy
2. the injected DI singletons when `HasInitialized` — legacy `IncomeView`/`ExpenseView` path
3. a snapshot from disk — only before any tab has loaded

**Never reorder that to read disk first.** `SharedServiceCore.SaveData` is fire-and-forget (`Task.Run`, nothing can await it), so reading income/expense back from disk is a race by construction — the test suite would go intermittently red with no app change. Reading the in-memory copy is both current and deterministic.

The corollary: **deleting data must empty the in-memory copy too, not just the JSON.** `SettingsViewModel.DiscardDeletedData` calls `TransactionRecords.DeleteAll()` on the Budget instances and marks the flags dirty. Without that, a delete leaves Budget still listing the rows and Loan/What If still computing affordability from them. Deleting *loan* data deliberately clears only the file — blanking the live loan form mid-session would wipe inputs the user can still see.

### Premium / Trial

`SharedServiceCore.TESTING_PREMIUM_OVERRIDE = true` currently bypasses all trial restrictions. **Comment this out before any App Store release.** Premium status is stored in `SecureStorage` under key `"IsPremium"`. `IsPremiumUser()` has both a sync overload (uses `.GetAwaiter().GetResult()` — safe only when the override is active) and `IsPremiumUserAsync()`.

**The premium offer is a modal page, not a popup.** `PremiumPromptPage` is pushed by
`PremiumPromptCoordinator` (`Services/`), which subscribes **once**, in `App`'s constructor, to
`InAppPurchaseViewModel.ShowPremiumBuyWindow` and pushes/pops the page to match the flag. Every
caller — the pages' `PremiumWindow.ShowPremiumBuyWindow = true` and `AppShell.OnNavigating` — ends up
setting that one flag, so none had to change. `InAppPurchaseView` survives only as an **empty shim**
whose property writes straight through to the view model. Two traps:

- **Attach after `ServiceLocator.ServiceProvider` is set.** `AppShell` is built *before* `App`'s
  constructor body (it is a dependency of the splash), so attaching from `AppShell`'s constructor
  crashed at launch with `Value cannot be null (Parameter 'provider')`, before the global exception
  handlers existed.
- **The shim's property is deliberately not a `BindableProperty`.** The page closes itself by clearing
  the view-model flag, which a bindable on the shim would never hear about; the next "show" would then
  be a no-change write and silently do nothing — the offer would appear once and never again.

Every way off the page clears the flag (`OnBackButtonPressed`, `OnDisappearing` for the iPad sheet
swipe, purchase/restore success), so a later request is always a real change.

### The affordability verdict: five bands, two ratios, one setting

> **Wording changed for Play/App Store policy (2026-12).** A calculator that says "AFFORDABLE" or "NOT
> AFFORDABLE" can be read as financial advice. The *logic below is unchanged*, but the on-screen words are
> now surplus levels: Comfortable → **Strong surplus**, Affordable → **Moderate surplus**, Tight →
> **Small surplus**, Very tight → **Minimal surplus**, negative → **Shortfall** (captions are the same
> words in capitals plus "(estimate)"). Where this document says a band name, read the new word. Never
> reintroduce "affordable / approved / eligible / can borrow" in user-facing copy or store assets.

`LoanViewModel.AnswerVerdictShort` (Loan hero, one word) and `AnswerVerdictCaption` (What If ▸ Answer,
a sentence) both come from `SurplusLevel()`, so they cannot disagree. A negative surplus is **Short /
NOT AFFORDABLE**; otherwise the band is the **weaker of two tests** — surplus as a share of monthly
income, and as a share of one month's repayment:

| Band | of income | of repayment |
|---|---|---|
| Comfortable | ≥ 25% | ≥ 50% |
| Affordable | ≥ 15% | ≥ 25% |
| Tight | ≥ 8% | ≥ 10% |
| Very tight | > 0 below that (and exactly 0) | same |

**Why two, and why not one.** The repayment test alone calls $500 spare on a $1,000 payment
comfortable; the income test alone ignores how big the payment is. The original rule — surplus ≥ one
month's repayment, else "Tight" — also misfired the other way: a high-loan user with thousands left
over saw "Tight" beside a large green figure. The surplus is **already net of the repayment**, so the
verdict is about the cushion left, not about whether the loan "passes".

The cut-offs are product guidance, **not lending-policy values**. One setting scales all of them:
`SharedServiceCore.GetAffordabilityBufferPercent()` (Settings ▸ Calculator defaults ▸ *Affordability
buffer*, default 15 = the table above, range 0–40; 0 makes any positive surplus Comfortable). It is
cached in a static because the verdict is read on every slider tick, and
`AffordabilityBufferChanged` makes `LoanViewModel` re-raise the verdict properties when it changes.
A test whose denominator is not positive (no income, no repayment) is skipped, not treated as zero.

`AnswerBufferNote` says what the band means in figures; `AnswerStressNote` shows the band again with
everyday costs (expenses + running costs, **not** the repayment) 10% and 20% higher. Both are bound on
What If ▸ Answer and notified next to the caption. The separate *Stress test* scenario is a different
thing — it is a rate break-even, not a cost rise.

### Australian mode is retired from the UI

The Australian-mode switch and its dependent stamp-duty switch are **hidden** in Settings
(`IsVisible="False"`), and `SettingsViewModel.LoadAustralianModeSetting` resets the stored
preference to false — so a device that had it on is brought back off rather than left in a state
the user can no longer see.

**The feature code and the eight per-state stamp duty tables are kept, with their unit tests.** The
reason for retiring it is maintenance, not correctness: jurisdiction-specific tax rules need
updating on every rule change, and this app is global. To bring it back, restore the two Settings
rows and delete the reset in `LoadAustralianModeSetting`.

### Theme System

Four themes: `Dark` (default), `Light`, `Forest`, `Warm`. Theme XAML files are **EmbeddedResources** in the main app assembly at `src/LoanCalculator/Extensions/Data/`. `ThemeHandler.LoadDefaultStyle()` loads `Theme.CommonStyles.xaml`, `Theme.CommonDataGridStyles.xaml`, and the selected theme file from embedded streams, clears all `LoanApp`-prefixed keys from `Application.Current.Resources`, and adds the new dictionaries. All views reference theme resources with `{DynamicResource LoanApp...}`.

The unit test `ThemeFiles_ShouldHave_EqualKeys` enforces that all four theme files define identical resource key sets — run it after adding any new theme key.

### Font System

Calibri was removed — it is proprietary Microsoft IP and cannot be redistributed in App Store apps. It was replaced with a selectable font system (same pattern as the WikiExtractor reference repo).

**When adding UI, always use `{DynamicResource DefaultFontFamily}` for `FontFamily`** — never `StaticResource` and never a hard-coded font name, or that control will not follow the user's choice.

- UI fonts in `src/LoanCalculator/Resources/Fonts/`: Lato, Nunito, Quicksand, Raleway, Merriweather, SourceSerif4, PlayfairDisplay, Pacifico (all `-Regular`).
  **Only Lato also ships `Lato-Bold.ttf`.** The others are Regular-only, so `FontAttributes="Bold"` has no bold face to select there and renders regular on iOS. If bold emphasis matters under another font, add its Bold file the same way (OFL licence).
- **NotoSans and OpenSans are PDF-only — never offer them in the UI picker.**
- Default is `Lato`, defined in `src/LoanCalculator.Core/Constants/RegisteredFonts.cs` (canonical list) and used as the Preferences fallback in `SharedServiceCore.GetAppFontFamilyAsync()`.

Runtime change flow: Settings picker → `SettingsViewModel.SelectedFontFamily` setter → `ChangeFontFamilyAsync` → `SharedServiceCore.SetAppFontFamilyAsync` (persists to Preferences) → `ApplyFontFamilyAsync` writes `Application.Current.Resources["DefaultFontFamily"]`, and every `DynamicResource` binding updates app-wide. On launch, `ThemeHandler.LoadDefaultStyle` → `LoadSavedFontFamilyAsync()` restores it.

### Navigation & Shell

Four-tab Shell: **Loan, Budget, What If, Settings**. Startup: `App` sets `MainPage = SplashPage`; `SplashPage` runs a hand-rolled animation sequence plus a background pre-warm, then swaps to `AppShell`.

**The splash has no entrance animation and no exit fade, deliberately.** It is composed at its resting state in `SplashPage.xaml` — nothing starts at `Opacity="0"`, scaled or offset — so it is simply visible when it renders. Duration is `max(PreWarmAsync, MinimumVisible)`, where the 700 ms floor exists only to stop a fast pre-warm turning the splash into a flicker. That is ~0.7–1 s, down from ~2.9 s.

Both animations were removed on 2026-10-06 because they cost ~1.8 s and bought nothing:

- The entrance ran every element in from `Opacity="0"`, so **~1.55 s elapsed before the pre-warm was even started**.
- The exit `FadeTo(0)` **could not cross-fade into anything.** `NavigateToShell` sets `Windows[0].Page` — an instant swap — and it runs *after* the fade. Those 280 ms faded the splash to blank before a hard cut. The dark brand gradient dissolving to the bare window is what a "washed-out splash" screenshot actually shows.

Removing them also removed a hang class. **Never `await` a MAUI animation on the startup path.** The platform animator may render an animation and never signal its task, so the await blocks forever and `NavigateToShell()` is never reached — the same mechanism as the Android `animator_duration_scale=0` hang below, and **not Android-specific**: the iOS suite hit it stuck on a fully-faded splash after the theme tests cycled `terminate_app`/`activate_app` a dozen times.

Two wrong shapes already tried, so they are not re-tried:

1. **Outer deadline only.** A single 6 s `SplashDeadline` around the whole sequence does bound the hang, but the hang was in the *last* step, so it converts "stuck forever" into "always waits 6 s on a blank splash" — strictly more visible to the user.
2. **Per-animation caps.** Racing each animation against its own duration works, but it keeps 1.8 s of animation nobody asked for on the critical path.

What remains: `SplashDeadline` (6 s) bounds `PreWarmAsync` only. The dots pulse is the one surviving animation — fire-and-forget, with a 30 s hard lifetime.

**Third wrong shape, and the worst: capping the dots loop.** Racing each dot's fade against a timeout looks like an improvement (a lost completion would otherwise freeze the dots mid-pulse). It is not. When completions never arrive, the loop abandons the in-flight animation and starts a new one every ~340 ms, three dots, without end — and every abandoned MAUI animation stays registered with the animation ticker. An 18-minute run accumulated roughly **9,000** of them, which starves the UI thread.

That **defeats `SplashDeadline`**, because it is reached by `await Task.WhenAny(...)` with the UI `SynchronizationContext` captured: the continuation can only run on that thread, so a flooded thread means `NavigateToShell()` never runs. The cap destroyed the very deadline meant to rescue the hang, and turned a benign stall into a permanent one. Diagnosis: splash stuck at **full opacity** (washed-out means the old exit fade, which no longer exists) with the deadline never firing.

So: **cosmetic animation must never compete with the handoff.** A bare `await` on a dead animation parks the dots loop on one pending task, which costs nothing. Earlier revisions of this file claimed a "3 s timeout" that was never in the code.

**Fourth wrong shape: pre-building `LoanView` during the splash to close Android's post-handoff blank-frame gap.** `LoanView` is a large Syncfusion-heavy page (`SfTabView`, several `SfPopup`s, charts) that is deliberately never pre-built in `PreWarmAsync` — see the comment there — because it hosts the first-launch disclaimer `SfPopup`, which flashes if built off-screen while still required. The attempt gated around that: only pre-build once the disclaimer is already accepted (every launch after the first), via `MainThread.InvokeOnMainThreadAsync`, with `SplashDeadline`/`HandoffFailsafe` both widened to absorb it. On a real Android device this produced an actual ANR (**"Loan Affordability Calculator isn't responding"**) after the page did load — and the blank-frame gap it was meant to close was *still there* beforehand regardless. Reverted; both deadlines back to their original values. An ANR is a worse failure than the blank frame it was trying to replace, so **do not re-attempt this by only tuning timings** — it needs an on-device trace of what `LoanView`'s construction is actually doing on the UI thread first (a Syncfusion control doing synchronous native/layout work on construction is the likely suspect, same family as the `SfPopup`/`SfExpander` overlay issues under Platform Gotchas below).

No push navigation and no registered routes. The only navigation is **modal**, pushed from `LoanView` with `Navigation.PushModalAsync`, for the two data-entry pages below. Each page exposes a `Task<bool> Completion` that the launcher awaits, so the caller can react after dismissal without the page knowing anything about LoanView.

A modal page must handle **every** dismissal route or its launch button dies silently for the session: the explicit button, `OnBackButtonPressed` (Android BACK), `OnDisappearing` as the fallback for the iPad/MacCatalyst sheet swipe, and a `finally` that clears the launcher's re-entry latch. `LoanDetailsPage` does all four — copy that shape for any new modal.

`IncomeView` and `ExpenseView` still exist in the repo but their `ShellContent` entries are
**commented out** in `AppShell.xaml` — they were merged into `BudgetView`. They are therefore
unreachable, which is *why* the DI singleton `IncomeViewModel`/`ExpenseViewModel` normally report
`HasInitialized == false`: nothing initialises them. Do not assume those singletons hold live data
(see **Cross-Tab Data Coordination**).

### Data entry lives on one page, not popups

**`View/LoanDetailsPage.xaml` + `WizardViewModel` (Core) is the single data-entry page.** Opened from the ⚡ `FabWizard`, by tapping the asset / deposit / loan figures on the Asset tab (three `OnAssetValueTapped` sites), and auto-launched on first run after the disclaimer.

It replaced two overlapping pages — Quick Setup (`WizardPage`) and Quick Input (`QuickInputPage`) — which were themselves `SfPopup` + `DataTemplate` blocks inside `LoanView`. Those were moved out because every defect under **Platform Gotchas** involves `SfPopup`; the extraction removed ~840 lines from `LoanView` and, because `x:Name` works outside a `DataTemplate`, deleted the `Loaded=`-capture-into-backing-field pattern both had needed.

**The organising rule: the page shows only figures you can change there.**

| Section | Fields | Behaviour |
|---|---|---|
| A — always shown | asset, deposit, loan amount | **Writes the model live.** No other screen lets you type these; the Asset tab shows them read-only. |
| B — only while empty | upfront costs, running cost, income, expenses | **Deferred to Apply.** Each has its own editing screen, so once a value exists the field is hidden and `WizardInheritedNote` names it in muted text instead. |

`IsVisible` on Section B binds the `Wizard*NeedsInput` inverses. Note `WizardUpfrontNeedsInput` reads `OtherExpenseTotalAmount`, which includes auto-computed stamp duty — so that field hides as soon as an asset price exists when stamp duty is active.

**Commit order is load-bearing — see `WizardViewModel.Commit()`.** Expenses, then the asset, then **exactly one** side of the deposit/loan split last, chosen by `LastEditedSplit`. The model has two degrees of freedom, not three (see **Cost increases grow the loan** below), so whichever amount is written last wins.

**The page does not bind `Entry.Text`, and must not start.** The handlers write `entry.Text` themselves, and the model rewrites the other two figures on every change, so a binding would be a competing write path. Grouping is applied on `Unfocused` only — reformatting mid-keystroke moved the caret backwards on Android, because the native `EditText` applies replacement text asynchronously and the caret index is computed against the old length. `BudgetView`'s amount entries use the same pattern.

### Cost increases grow the loan, never the deposit

`HomeLoanInformation` stores a total (`PropertyAmount + OtherExpenseTotalAmount`) plus **one split point**. Every amount setter rewrites both sides via `ProcessDepositCalc`, so asset/deposit/loan can never be set independently.

`LoanViewModel.PropertyAmount` and all six expense setters force a recompute by self-assigning **`HomeLoanInfo.DepositAmountDirectInput`** — preserving the deposit and re-deriving the loan. **Do not change these to self-assign the loan.** They used to, which meant the loan never moved and every cost rise was credited to the user's savings:

```
asset 600k, deposit 100k, loan 500k  →  +20k upfront  →  deposit 120k, loan 500k   ✗
                                     →  +50k asset    →  deposit 170k, loan 500k   ✗
```

The deposit is money the user has; the loan is what they must borrow. Three tests in `LoanViewModelTests` pin this (`Raising*_GrowsTheLoanAndLeavesTheDepositAlone`).

### Horizontal page inset is 12, set in one place per page

Every page and tab container uses `Padding="12,0"` (or `12,…` where vertical differs) and **cards carry no horizontal margin** — `ExpanderCardStyle` is `Margin="0,5"`, vertical only. Container padding and card margin used to stack, giving 16–32pt per side depending on the screen. If the inset needs changing, change the container value; do not add margins to cards.

**Before zeroing a card's margin, confirm the container actually has the padding.** Settings had
none — its content `VerticalStackLayout` was bare and the inset lived *entirely* in each card's
`Margin="16,0"`. Zeroing those to honour the rule above left every card flush to both screen
edges. `SettingsView.xaml:196` now carries the `Padding="12,0"`, which is what makes the rule true
there rather than assumed.

Two other things that look like the same attribute but are not:

- A `BoxView` separator's `Margin="16,0"` **inside** a card is row alignment — it matches the
  `Padding="16,10"` of the rows it divides and has nothing to do with the page edge. Settings has
  17 of these and 6 real cards, all reading `Margin="16,0"`; a single find-and-replace hits both.
- Section header labels sit 4pt further in than the cards (`Margin="4,…"` on top of the
  container's 12 = 16). That offset is deliberate, so it has to be re-derived, not preserved
  verbatim, whenever the container value changes.

An indentation-based ancestor walk is not good enough to audit this — multi-line attributes and
closed-but-indented siblings both mislead it. Parse the XAML and sum `Padding` down the real
element tree, skipping `SfListView`/`DataTemplate` subtrees (list items are inset by the list).

### A list that must hug its rows AND scroll needs three settings, not one

The Budget lists (Income, Expenses, Asset costs) are one rounded card whose bottom edge sits where
the last row ends — but Expenses has ~23 categories and has to scroll. Those two requirements pull
against each other, and each was fixed on its own first, breaking the other:

- `AutoFitMode="Height"` sizes `SfListView` to its content, which **switches off its own scrolling**.
  Alone, a long list is clipped with no way to reach the bottom.
- `AutoFitMode="None"` + `VerticalOptions="Fill"` scrolls correctly but stretches the card into a
  tall empty box around one row.

What works is all three together: a **`ScrollView`** wrapper, `AutoFitMode="Height"`, and
`VerticalOptions="Start"` on the `Border`. The list measures to its content, the Border wraps that,
and the ScrollView supplies the scrolling the list gave up. No nested-scrolling conflict, because a
content-sized `SfListView` does not scroll. Remove any one and one of the two bugs returns.

Related, and the actual cause of a whole-page collapse: **the three tabs must share one skeleton.**
Asset costs had a nested Grid (fixed rows outside, one `Height="*"` row holding the list) while
Income and Expenses were flat with every row `Auto`. A FAB has nothing to anchor to without that
flex row, so it landed against whatever its assigned row measured — over the section header. Moving
it between rows cannot fix that; the row definitions are what is wrong. All three are now:

```
outer:  row 0 Auto = summary boxes   row 1 Auto = switches   row 2 *  = ↓
inner:  row 0 Auto = search          row 1 Auto = header     row 2 *  = ScrollView(list) + empty state + FAB
```

Verify this by **parsing the XAML and printing each child's `Grid.Row`**, not by reading it — three
separate row-assignment bugs here were invisible on inspection (a missing `Grid.Row` defaults to 0,
silently stacking elements on top of each other).

### SfPopup ContentTemplate Binding

**Deprecated: all numeric-entry popups have been converted to pages.** This section remains for reference only for the two static informational popups still using `SfPopup` (Settings' Disclaimer and Privacy Policy popups). Numeric data entry now uses `TransactionEntryPage` (for Income/Expense across Loan Add Asset Expense and Budget Income/Expense add/edit) and `UpfrontCostsPage` (for upfront costs and Australian state selection).

For any future popups, `SfPopup.ContentTemplate` DataTemplate does **not** inherit the page's `BindingContext` automatically. Always set it explicitly on the root element inside the template:

```xml
<sfPopup:SfPopup.ContentTemplate>
    <DataTemplate>
        <VerticalStackLayout
            BindingContext="{Binding Source={x:Reference thisPage}, Path=BindingContext}">
```

This requires `x:Name="thisPage"` on the `ContentPage`. Without this, `SfComboBox` and interactive controls inside the popup will not bind correctly.

`SfComboBox` inside `SfTextInputLayout` inside `SfPopup` does not render its selected value text — use `SfComboBox` directly (with a plain `Label` above it) instead. Also set `AutoSizeMode="Height"` on the `SfPopup` so content is not clipped.

### SfPopup content washes out to near-illegible if it uses the generic theme colours

The Settings page's Disclaimer and Privacy Policy popups (`SettingsView.xaml`) used the generic
`LoanAppDefaultBackgroundColor`/`BorderControlBackgroundGradientBrush`/`LoanAppDefaultForegroundColor`
tokens for their `ContentTemplate` card — a `Border` inside a `BindableLayout` inside a
`ScrollView`, two `DataTemplate`s deep inside the popup. Despite those tokens being independently
high-contrast in every theme (checked directly against the hex values), the rendered card washed
out to a pale, barely-legible tint, worst in Dark theme. The popup's `HeaderTemplate`/
`FooterTemplate` — same tokens, one `DataTemplate` deep instead of two — rendered correctly, so
whatever caused it is specific to that deeper nesting, not a broken resource or a wrong colour
value. **Root cause not isolated** — do not take "two DataTemplates deep" as a proven mechanism,
only as the one structural difference found before moving to the fix below.

The first-launch disclaimer (`Controls/PopupDisclaimerView.xaml`) has the *identical* nesting
depth and renders correctly, using its own dedicated colour family instead:
`LoanAppPopupBg`/`LoanAppPopupFg`/`LoanAppPopupSurface`/`LoanAppPopupMuted`/`LoanAppPopupAccent`/
`LoanAppPopupButtonBg`/`LoanAppPopupButtonFg` (defined per-theme alongside the other `LoanApp*`
keys). **Fix: use that family for any popup content card, not the generic tokens** — matching it
is what fixed `SettingsView.xaml`'s two popups, independent of why the generic ones failed here
specifically. If a *new* SfPopup content card looks washed out, reach for `LoanAppPopup*` first.

Also found alongside this: `AcceptButtonText="Accept"` was set on both `SettingsView.xaml` popups
but not on the working reference. It is `SfPopup`'s own built-in one/two-button footer API, which
does nothing when a custom `FooterTemplate` is also supplied (as both of these do) — the two
mechanisms were never meant to be combined. Removed as dead configuration; unconfirmed whether it
contributed to the washout, but it did not belong regardless.

### SfNumericEntry Quirk

`SfNumericEntry.ValueChanged` fires on Enter, spin button, or **focus change only** — not on every keystroke. Inside `SfPopup`, tapping Save before unfocusing the field means the new value is never written back. Use a plain `Entry` with `Keyboard="Numeric"` and bind to a string property (`IncomeEntryAmountText`) that parses to `double` on set. This is already in place for the add/edit forms.

---

## Performance — what was measured, what worked, what to leave alone

Customers reported slow first-tab loads, a laggy deposit slider, and slow modal close. Everything
below was measured with the Debug-only `[PERF]` log (Debug on the iOS simulator — it **overstates**
Release, so compare before/after, never read the figures as absolute).

### Measuring: `PerfTrace`

`Extensions/PerfTrace.cs` — `using (PerfTrace.Measure("name")) …` prints `[PERF] name: N ms`, compiled
out of Release. `run-ios.sh`'s log filter includes `[PERF]`. In place around every tab's
`InitializeComponent`, the custom controls built inside them (`ctl …`), `BudgetView.OnAppearing`'s steps,
and the modal Save → pop path. One command to read it:

```bash
./run-ios.sh --logs 2>&1 | grep --line-buffered PERF
```

**Measure before fixing — most first guesses here were wrong.** The billing plugin (`CrossInAppBilling`)
was suspected for a 310 ms gap (it cost 27 ms); the disclaimer regex parse was suspected (9 ms); the
Budget refresh after a modal Save was suspected (1–5 ms). Each was disproved by one extra `PerfTrace`.

### Result so far (Debug, simulator, per-page `InitializeComponent`)

| Page | Before | After |
|---|---|---|
| Loan | 1,151 ms | ~475 ms (914 ms on a fresh install, while the first-launch disclaimer builds) |
| Budget | 1,232 ms | ~350 ms |
| What If | 1,613 ms | ~725 ms |
| Settings | ~1,070 ms | ~320 ms |

### The pattern that did most of it: lazy tab/section bodies via `DataTemplate`

A page's XAML is inflated **in its constructor**, and `AppShell` constructs each page on the first tap of
its tab (`ContentTemplate`), before `OnAppearing` — so nothing in `OnAppearing` can cover it. Anything
not visible on arrival should not be in that constructor. Move the body into a `DataTemplate` in the
page's `Resources`, leave an empty `ContentView` host, and `CreateContent()` it the first time it is
needed. Applied to: What If ▸ Projection (`EnsureProjectionContentBuilt`), Budget ▸ Expenses / Asset
costs / Summary (`LazyTabContent`), Settings ▸ four expander bodies and the two info popups. (What If ▸
Insights predates this and uses a separate `InsightsTabView` control instead.)

The cost is **moved, not removed** — Projection costs ~840 ms when first opened, Budget's tabs 210–300 ms
each, Settings' popups 420/280 ms. That is the right trade because most sessions never open them, but
it makes the *first* tap on those slower than it used to be.

Gotchas, each hit or verified here:

- **Names inside a `DataTemplate` get no generated field.** Code-behind that used them (`ProjectionChart`,
  `lstEntry`, `TopExpensesList`, …) must reach them with `FindByName` on the created content. Keep the old
  name as a lazy property whose getter builds the content if needed, so every existing call site compiles
  unchanged and there is no ordering to get wrong.
- **`View` is ambiguous inside `namespace LoanCalculatorMaui.View`** — use `Microsoft.Maui.Controls.View`.
- **Anything that touched the moved content before it exists must be guarded or moved into the build.**
  `BudgetView.UpdateSummaryLabels` returns early until Summary is built (and runs once on build); the
  asset list's sort and `BindingContext` run on build; the ctor's `ProjectionRoot.BindingContext` moved
  into `EnsureProjectionContentBuilt`.
- **Build after the premium gate**, so trial users never pay for a tab they cannot open.
- **iOS touch fix and slider theme refresh ran in `OnAppearing`, before the content existed** — re-apply
  both after building (`SliderThemeRefresher.Refresh(host)`, `ApplyToExpanders`).
- Page-level event handlers inside a template (`Clicked="OnX"`) and `x:Reference` to a name in the *same*
  template both work.
- Expander bodies are built from `Expanding` using the host's `ClassId` as the template key — one generic
  handler, no per-expander wiring.
- **A `ContentView.xaml.cs` with CRLF line endings defeats a plain-text replace.** A Python
  `str.replace` silently matched nothing and left a missing helper; always assert the match count.

### Slider: three separate costs

1. `LoanViewModel.AffordabilityRawValue` built a whole `PdfDataInsightsModel` — which regroups the full
   payment schedule (360–1,560 terms) — on **every read**, and a tick reads it ~6–10×. It is now
   `ComputeMonthlySurplus()`: income − (expenses + monthly repayment + running costs), identical result
   (pinned by `SliderTickBenchmarkTests`), ~235–1,400× cheaper per read.
2. A deposit tick raised ~61 `PropertyChanged`; a drag now raises ~22 via
   `BeginLiveEditKeepingLoanFiguresLive()` — the existing `BeginLiveEdit` coalescing, but still raising the
   figures the Loan page itself shows. The full pass runs once, at `EndLiveEdit`.
3. **`SfSlider` has no `DragStarted`/`DragCompleted` events** — only `DragStartedCommand` /
   `DragCompletedCommand`. They are assigned in `LoanView`'s constructor; `OnDisappearing` closes any
   drag left open so the app can never be stuck coalescing (an unmatched `Begin` makes figures silently
   stop updating *everywhere*).

### Modal close

`PopModalAsync` itself is the cost (~650–830 ms on the simulator, mostly the dismissal animation); the
app's own work around it is ~5–15 ms. So the three data-entry modals (`TransactionEntryPage`,
`LoanDetailsPage`, `UpfrontCostsPage`) pop with `animated: false`. Their list/notification refresh runs
**after** the pop (`Config.OnSavedRefresh`; `LoanViewModel.RunWhenLiveEditEnds`; `EndLiveEdit` delayed
350 ms in `OnDisappearing`) — which cost almost nothing to move but keeps the dismissal from waiting on it.
`Config.OnSaved` (persist + dirty flags) deliberately stays *before* the pop.

### SfPopup cost, and what is left

An `SfPopup` is ~90–125 ms to construct whether or not it is shown, and a full-screen one is another
~330 ms when it opens. That is why the premium offer became a page and the first-launch disclaimer is
now built **only while it is required** (`PopupDisclaimerView` reads the splash-cached `IsPopupRequired`;
repeat launches skip ~450 ms). Still `SfPopup`: the first-launch disclaimer (once per install) and
Settings' Disclaimer and Privacy popups (built on first open). Accepted as one-off costs.

### Deliberately left alone

- **iOS Release build settings** (`UseInterpreter=true`, `Optimize=False`, `MtouchLink=None`, linking
  off). Added in "fix: iOS version fix in TestFlight", so almost certainly a crash workaround. Probably the
  biggest remaining lever on a real device, and **not touched** — Debug-simulator numbers cannot say.
- **`Task.Delay(100)` in `LoanView`/`BudgetView.OnAppearing`** — an intentional "let the skeleton render
  first" yield.
- **Pre-building pages during the splash** — failed twice already (see Navigation & Shell).
- Sentry `TracesSampleRate = 1.0` — an observability decision, not changed.

## Platform Gotchas (hard-won — read before debugging a platform oddity)

### Syncfusion iOS drawing overlays swallow taps

**Symptom:** a Syncfusion control does nothing when tapped on **iOS only** — no error, no exception. Setting `SelectedIndex` programmatically works, and controls *inside* the content work, so only touch delivery to the control's own chrome is broken.

**Cause (Syncfusion.Maui 33.2.6 defect).** These controls add a drawing layer (`LayoutViewExt` / `PlatformGraphicsViewExt` wrapping a `NativePlatformGraphicsView`) as the **last sibling**, covering the same rect as the real interactive view. On iOS last sibling = topmost, and the layer has `UserInteractionEnabled = true` but **zero gesture recognizers** — so iOS hit-testing stops there, accepts the touch, and handles nothing. Android dispatches touches differently, hence iOS-only.

**Fix:** `src/LoanCalculator/Extensions/SyncfusionIosTouchFix.cs` walks the native subtree and sets `UserInteractionEnabled = false` on any such overlay that has no gesture recognizers. `ApplyToTabView` (depth ≤ 3, height ≤ 120 so tab *content* charts/grids are untouched) and `ApplyToSegmentedControl` (scoped to that control's subtree — charts must keep graphics-view touches for tooltips). Called from `OnAppearing` in `LoanView.xaml.cs` and `BudgetView.xaml.cs` under `#if IOS || MACCATALYST`. **Re-check this on any Syncfusion upgrade** — it may become unnecessary, or the internal class names may change.

Known still-unwired: `UpfrontAustraliaStates` (the other `SfSegmentedControl`, `LoanView.xaml:449`) lives inside a popup `DataTemplate`, so XAML generates no code-behind field. If it cannot be toggled, walk the visual tree when the popup opens.

**Third instance — `SfExpander` (fixed 2026-10-06), and the one that breaks the pattern.** Tapping an expander header did nothing on the Loan page while Settings' expanders worked, with *identical* markup and *identical* native trees. The measured tree of a collapsed expander:

```
LayoutViewExt (402x30)                      expander root
| LayoutViewExt (402x30) gestures=4         header — the real tap target
| LayoutViewExt (402x0)  gestures=0         content, zero-height while collapsed
| LayoutViewExt (402x30) gestures=5         ← drawing layer, LAST sibling = topmost
| | NativePlatformGraphicsView  touch=False
```

**The important lesson: gesture-recognizer count is NOT a reliable test for "decorative" in Syncfusion's iOS views.** The tab-strip and segmented-control overlays carry zero recognizers, so both earlier fixes match on `GestureRecognizers.Length == 0`. This overlay reports **five** — so every matcher built on that assumption skipped the one view that mattered, across three attempts. `ApplyToExpanders` therefore matches on *structure*: a layout wrapper whose **only child is a graphics view**. It inspects only the expander's **direct subviews**, so content charts and grids keep the touches they need.

Two dead ends recorded so they are not repeated: the Settings/Loan asymmetry looks like proof this is *not* the overlay defect — it is not proof, the overlay is present on both pages. And `ApplyToTabView` is not to blame for it; a dump showed every view still `touch=True`.

**How this was actually found, after three failed guesses from reading code:** `window.HitTest` at the header centre, plus a dump of the hit view's ancestor chain and a reference check for whether the hit was even inside the expander. The ancestry named the interceptor in one run. Reach for that probe early — it is in the git history of `SyncfusionIosTouchFix.cs` if it is needed again.

**Debugging technique that cracked it:** `UIWindow.HitTest(point, null)` to ask iOS which view *would* receive the touch, plus a recursive subview dump logging class / frame / `UserInteractionEnabled` / recognizer count. Note `run-ios.sh`'s log filter only passes lines matching `error|Error|exception|…`, so plain `Console.WriteLine` is invisible unless you use `--logs` or add your tag to the filter. **Also: probing at `OnAppearing` shows inner views with zero frames** because layout has not happened — a measurement artifact, not the bug. Re-probe a few seconds later.

**Wrong turns not worth repeating:** "`NavBarIsVisible="False"` puts headers under the status bar" is FALSE (MAUI already applies the iOS safe-area inset); a lingering full-screen `SfPopup` overlay was ruled out.

### `BackgroundColor` takes a Color; a gradient needs `Background`

`BackgroundColor` is a `Color` property and `Background` is a `Brush` property. Assigning a
`LinearGradientBrush` resource to `BackgroundColor` **compiles, raises no binding error, and paints
nothing.** The element renders transparent against whatever is behind it.

`BorderControlBackgroundGradientBrush` is a `LinearGradientBrush` in all four theme files, and it
was assigned to `BackgroundColor` in **32 places** across six views — every card using it was
unpainted. It surfaced three separate times as "the gradient from the prototype is missing" before
being recognised as one systematic error rather than three local ones, and once as unreadable text
(dark foreground on an unpainted card, on What If ▸ Answer).

**It has two syntaxes, and auditing only the first misses the worst case.** A `Setter` inside a
`Style` is the same bug with none of the visibility, because it breaks every element using that
style at once — `ExpanderCardStyle` carried it, so *every* expander card in the app was unpainted.
That is what made the Insights panels look like they had "a gap round the border": the body of the
card painted nothing, so the page background showed between the rows card and the card's own
stroke. Only the header looked right, because it takes its gradient from a different style.

Audit **both** forms:
```bash
grep -rn 'BackgroundColor="{DynamicResource [A-Za-z]*Brush}"' --include='*.xaml' src/
grep -rn 'Property="BackgroundColor" Value="{DynamicResource [A-Za-z]*Brush}"' --include='*.xaml' src/
```
Anything that matches is a bug. The reverse — a `Color` assigned to `Background` — is fine; MAUI
wraps it in a `SolidColorBrush`.

### A `Brush` has no `Opacity` — and a bad XAML attribute crashes the page on load

`<SolidColorBrush Color="…" Opacity="0.5" />` is not valid: `Opacity` belongs to `VisualElement`,
not `Brush`. Written on the Loan page's "My loans" chip it made `LoanView.InitializeComponent()`
throw, so **the whole app crashed on load** — the Loan tab is the first page. To tint a control, use
the `FrequencyChip` construction: a `Border` for the outline, a `BoxView` fill layer with its own
`Opacity`, the label on top. (Also why that fill is a `BoxView`: `BackgroundColor` on a `Border` does
not paint, and the app-wide `BoxView` style sets a grey `BackgroundColor`, so set it explicitly.)

When a page crashes at launch after a markup change, suspect the markup first; a stack trace for it is
a `XamlParseException` and is easy to miss behind the MAUI marshal boundary.

### Saved loans and Compare

`SavedLoan` holds loan **inputs only**, including the itemised running costs (`RunningCosts`:
`null` = "not captured, leave the current ones alone", empty = "none, clear them"). Loading goes through
`SavedLoanMapper.Apply`, which follows `WizardViewModel.Commit()`'s order — costs, asset, then exactly
the loan amount last — so a saved loan can never credit its upfront costs to the deposit. `SavedLoanStore`
serialises writes through a `SemaphoreSlim` and treats an unreadable file as empty.

`LoanComparison` is pure (two `SavedLoan` snapshots in, rows and a headline out) and never touches the
live `LoanViewModel`. Two rules in it are easy to undo by accident: payments of different frequencies
are shown **as made** (untinted) with a separate "≈ per month" row that *is* compared, and the colours on
the Compare page are per plan (`LoanAppComparePlanA/B(Text)Color`) — never teal/amber, which already
mean principal/interest in the split bars. The `…TextColor` keys are separate from the fill keys because
text needs its own contrast on each theme's background.

UI tests for both are in `SavedLoansTests`. Their prompts and confirmations are **native dialogs**
(no `AutomationId`, `Save` vs `SAVE` by platform), so they are driven by structure —
`AppDriver.EnterTextInPrompt` / `AcceptDialog` — not by text, which would also match the identically
worded row chips behind the dialog.

### `SfTabView.SelectedIndex` assigned in code does not raise `SelectionChanging`

Syncfusion raises `SelectionChanging` for a **user tap on the tab strip only**. Setting
`tabView.SelectedIndex` from code changes the tab silently — no event, no handler.

That matters because `SelectionChanging` is where this app does per-tab arrival work, and two
separate things broke on it in `WhatIfView`:

- **Projection rendered completely empty** when reached from Budget's "See the projection ›" link,
  which sets `WhatIfView.PendingTabIndex` and lets `OnAppearing` assign the index. `RefreshProjection()`
  is the *only* thing that fills that tab — summary figures, growth percentages, chart series and
  both data pagers are all populated imperatively — so none of it ran. Tapping any other tab and
  coming back populated it, which made the bug look intermittent rather than structural.
- **The premium gate was bypassed**, handing trial users Projection for free, because the gate lives
  in the same handler.

Fixed by extracting `EnterTab(int index)` — gate, then refresh — called from the user path (via
`e.Cancel`) *and* from the programmatic path. It is also called for the **already-selected** tab on
arrival, because simply landing on the page raises nothing either: that is why the Answer tab's
chart was empty on first visit.

So: **any per-tab work must live in a method both paths call, never in the event handler alone.**
`SelectedIndex` is also a `double` on `SfTabView`, not an `int`.

**The same class of bug, one step worse, hit Insights.** After it moved off LoanView, *nothing in
the app set `IsInsightsTabActive` or called `RefreshInsightsTabPropertyChanged()` at all* — the
obligation lost its owner entirely rather than just one of its two entry points. `BuildInsights()`
therefore never ran, `InsightsDetails` stayed empty, and all nine panels rendered their accent bar,
their `ⓘ` and their expander chrome with **no label and no value** — which reads as a styling fault,
not as missing data. Insights was also premium-gated on its old page, so it was free as well.

`IsInsightsTabActive` is doubly load-bearing: it gates `UpdateInsightCharts()` inside the shared
notification path, so arriving needs `ForceUpdateInsightCharts()` (the guarded path checks a flag
being set in the same breath), and leaving must clear it or nine charts recompute on every
notification for a page that is off screen.

When moving a tab between pages, grep for **every** flag and refresh method the old host called and
confirm each has a new caller. A silent `grep` returning nothing is the signature of this bug.

### Syncfusion controls that *draw* their content are invisible to accessibility

Because the value is painted into a graphics view rather than rendered as a native text node, **no automation tool can read it**:

- A collapsed `SfComboBox` exposes no text child on iOS. Its accessibility label reports control *state* (literally `"Drop down button pressed"`), and its subtree holds only `<AutomationId>_DownButtonView`.
- It can be *driven* but not *read back* (the drop-down's rows ARE real accessible nodes). **Assert on what a selection changes, not on what the combo displays.**
- On **Android** the drop-down never opens under UiAutomator2 at all, so theme/currency selection cannot be driven there — the UI tests skip those cases with a stated reason. Reading the value *does* work on Android, from an `android.widget.EditText` child.
- Expect the same for charts (`SfCartesianChart` is in the tree but carries no readable value).

### iOS: you cannot type into any field — check the simulator keyboard FIRST

**Before suspecting a single line of app code**, check this:

```bash
defaults read com.apple.iphonesimulator ConnectHardwareKeyboard   # 0 means your Mac keyboard sends NOTHING
```

With it `0`, typing on the Mac keyboard does nothing in any field, in any page, anywhere in the
app. Fix: focus Simulator and press **⇧⌘K** (I/O → Keyboard → Connect Hardware Keyboard) — takes
effect immediately, no restart.

**This cost most of a day.** It presents as a convincing app bug and defeats code reasoning,
because every observation fits an app-side cause:

- The field focuses normally and shows the iOS **Paste / Select All / AutoFill** menu, because that
  menu only needs first responder, not a keyboard.
- A `Focused` event fires; no `TextChanged` ever does.
- `IsReadOnly`, `IsEnabled` and `InputTransparent` all read correct.
- **Android works perfectly**, because the Android emulator maps the host keyboard by default — so
  it looks exactly like an iOS-only platform defect, of which this repo genuinely has several.
- Other controls on the same page (sliders, buttons) work, so touch delivery is clearly fine.
- Appium tests pass, because `EnterText` injects via XCUITest and never needs a keyboard — so the
  suite cannot catch it and "the tests pass" does not mean a human can type.

Sibling trap to `animator_duration_scale` below: both are **simulator/emulator settings that
masquerade as app bugs** and survive reinstalling the app. When input or animation behaves
impossibly, suspect the device configuration before the code, and **measure before theorising** —
instrument a `TextChanged`/`Focused` handler and look at the log rather than reasoning from source.

### Android: `animator_duration_scale = 0` hangs the app on the native splash

**Not an app bug.** MAUI's `FadeTo`/`ScaleTo`/`TranslateTo` are driven by the platform animator; at scale 0 they never signal completion, so `SplashPage.RunSplashAsync` never finishes awaiting, `NavigateToShell()` never runs, and no frame is ever rendered.

Signature: stuck on the **native** splash (not the MAUI one); `adb shell dumpsys window | grep mCurrentFocus` → `null` while `mFocusedApp` *is* MainActivity; main thread logs `Explicit concurrent mark compact GC freed ~64KB` every ~1.6 s forever (that is `AnimateDotsAsync` spinning); Appium then fails every lookup with `Timed out waiting for the root AccessibilityNodeInfo`, because an unfocused window exposes no accessibility tree.

Fix all three in one go — checking only `animator_duration_scale` has missed this twice:

```bash
for s in animator_duration_scale window_animation_scale transition_animation_scale; do
  adb shell settings put global $s 1.0
done
```

**These settings are global** — they survive reinstall, uninstall and emulator reboot, so the app looks permanently broken long after whatever set it. Ways it gets set: manually as a "make tests less flaky" step; Appium's `appium:disableWindowAnimation=true`, which zeroes all three (deliberately **not** used — see the comment in `AppDriver.BuildAndroidOptions`); an emulator snapshot captured mid-test-run; and, until 2026-10-06, `run-uitests.sh` itself.

**The script bug worth knowing about, because it latched.** `run-uitests.sh` zeroes the two *system* scales for a run and restores them on exit. It used to capture the current value as "the original" — so after any run that died without its trap firing (SIGKILL, closed terminal, emulator snapshot), the scales were already 0, the next run recorded `0` as the original, and dutifully restored `0`. Once corrupted it stayed corrupted and every later run re-confirmed it. It now **repairs all three to 1.0 on startup if any is zero, and always restores 1.0** rather than a captured value. A corrupted device therefore heals itself on the next run.

### Android: brief white screen between the native splash and the first page

**Confirmed and fixed** (verified on a real device after the change below). The native splash
(`Maui.SplashTheme`, dark branded drawable) covers the launch window correctly, but everything
*after* it sits on `Maui.MainTheme.Base` — the SDK-generated base theme — which the MAUI template
never gives an `android:windowBackground`/`android:colorBackground` of its own. It falls through
to its parent, `Theme.MaterialComponents.DayNight`, whose default background in light mode is
**white**. Once Android considers the splash phase over, the window has nothing painted yet
except that white default, until `LoanView` — a large Syncfusion-heavy page (`SfTabView`, charts,
popups) — finishes constructing its native view tree and paints its own themed background.
Constructing that much native content cold is measurably slower on Android than the iOS/Windows
equivalent, which is why this was Android-only and lasted long enough to notice.

`colors.xml`'s existing comment ("no ... flash on Android launch or during the splash → AppShell
hand-off") shows this was already half-fixed once — `colorPrimary`/`colorPrimaryDark` were set
dark for exactly this reason — but those affect old-style status-bar/action-bar chrome, not the
one attribute that actually paints empty space (`windowBackground`/`colorBackground`).

**Fix:** `src/LoanCalculator/Platforms/Android/Resources/values/styles.xml` (new file, no `.csproj`
entry needed — same implicit globbing that already picks up `colors.xml`) overrides
`Maui.MainTheme.Base` to add `android:windowBackground`/`android:colorBackground` =
`@color/colorPrimaryDark`. It copies every other item from the SDK-generated version verbatim
rather than only adding the two new ones — redeclaring a same-named Android style risks being a
full replacement rather than a per-item merge, and a partial redeclaration would have silently
dropped the theme's button/checkbox/dialog styling across the whole app. **If a future MAUI SDK
upgrade changes what `Maui.MainTheme.Base` generates, diff this file against the newly generated
one** (`obj/<config>/<tfm>/lp/*/jl/res/values/styles.xml`) and bring the two background items
forward into whatever the new base now contains, for the same reason.

If a *new* styling oddity turns up on Android only — a native widget looking different than
before, a colour that doesn't match any theme — check this file first before suspecting XAML; it
is the one place something now overrides an Android-wide default rather than a page-level style.

### Android build: stale `obj/` referencing a dropped ABI

`error XAWAS7023 DirectoryNotFoundException … android/assets/x86_64/he/Microsoft.Maui.Controls.resources.dll` — delete the Android `obj/` and `bin/` subdirectories and rebuild. Worth trying whenever an Android build fails inside `MonoAndroidHelper`.

---

## Key Files Quick Reference

| File | What it does |
|---|---|
| `src/LoanCalculator/MauiProgram.cs` | DI registration, Sentry, Syncfusion license |
| `src/LoanCalculator/App.xaml.cs` | Global exception handlers, purchase restore, splash handoff |
| `src/LoanCalculator.Core/Services/SharedServiceCore.cs` | Static helpers: SaveData, LoadDataFile, premium check, dirty flags, currency list |
| `src/LoanCalculator.Core/Models/ViewModels/ExpenseEntryViewBaseModel.cs` | Shared add/edit form state (entry fields, frequency, amount text, add/update logic) |
| `src/LoanCalculator.Core/Themes/ThemeHandler.cs` | Theme loading from embedded resources |
| `src/LoanCalculator/Extensions/Data/Theme.CommonStyles.xaml` | Shared styles + typography token system (`FontSizeSmall/Body/Medium/Large/Heading`, `MarginSection`) |
| `src/LoanCalculator/run-ios.sh` | iOS simulator build + launch script |
| `src/LoanCalculator/Extensions/PerfTrace.cs` | Debug-only `[PERF]` stopwatch logging (see Performance) |
| `src/LoanCalculator/Services/PremiumPromptCoordinator.cs` | Shows/hides `PremiumPromptPage` from `InAppPurchaseViewModel.ShowPremiumBuyWindow` |
