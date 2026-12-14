# Useful Commands

When running in windows pwsh if it does not allow 
```
Set-ExecutionPolicy -ExecutionPolicy Bypass -Scope Process
```

Every command that runs this repo, sectioned by what it does, with the combinations each one
takes. Run everything from `src/LoanCalculator/` unless the section says otherwise. `.sh` scripts
are zsh and need macOS (iOS tooling, `xcrun simctl`); `.ps1` scripts run on Windows PowerShell and
on macOS/Linux PowerShell (pwsh) alike. Where a `.sh` has no `.ps1` counterpart, that's called out
explicitly — don't assume one exists.

> **Note on this file:** generated from the scripts' own `--help`/usage headers and CLAUDE.md as of
> 2026-10-09. If a script's usage comment changes, this file can drift — check the script itself
> when in doubt, especially for the exact flag spelling.

---

## 1. Build

```bash
cd src/LoanCalculator
dotnet build LoanCalculatorMaui.csproj -f net10.0-ios27.2 -c Debug
dotnet build LoanCalculatorMaui.csproj -f net10.0-android36.0 -c Debug
dotnet build LoanCalculatorMaui.csproj -f net10.0-maccatalyst -c Debug
```

Swap `-c Debug` for `-c Release` for a release build of any target.

---

## 2. Run the app

### 2.1 iOS Simulator — `run-ios.sh` (macOS only, no `.ps1` equivalent — iOS simulators don't exist on Windows)

```bash
cd src/LoanCalculator
./run-ios.sh                                    # iPhone 18 Pro (default), filtered logs
./run-ios.sh --ipad                             # iPad Pro 13-inch (M5)
./run-ios.sh --device "iPad mini (A17 Pro)"     # any named simulator
./run-ios.sh --logs                             # stream ALL app output, no filter
./run-ios.sh --nologs                           # launch silently, no log streaming
```

Combinable: `--device <name>` with `--logs`/`--nologs` (`--ipad` is really a canned `--device`, so
don't combine it with `--device`). Builds, installs, launches with `--console-pty`, filters log
output to app-relevant lines by default. Plain `Console.WriteLine` shows up in the terminal.

### 2.2 Android emulator — `run-android.ps1` (Windows, macOS, Linux via `pwsh`)

```powershell
cd src/LoanCalculator
pwsh ./run-android.ps1                          # Medium_Phone_API_36.1 / first available phone AVD
pwsh ./run-android.ps1 -Tablet                  # prefer a tablet-shaped AVD
pwsh ./run-android.ps1 -Avd <name>              # a specific AVD by name (overrides -Tablet)
```

`-Avd` and `-Tablet` are mutually exclusive in effect — pass one or the other, not both. If an
emulator is already running, this script reuses it regardless of which flags you pass. Discovers
the Android SDK (`ANDROID_HOME`/`ANDROID_SDK_ROOT`, else common install paths) and a JDK 17+
(`JAVA_HOME_OVERRIDE` to force one) automatically; builds, installs, and launches the app.

**This is a deploy-and-launch script, not a test runner** — it has no equivalent to
`run-uitests.sh`/`run-uitests-parallel.sh` below. See §4 for why that matters on Windows.

### 2.3 MacCatalyst

No run script — build with `-f net10.0-maccatalyst` (§1) and launch the produced `.app` directly,
or run from Visual Studio/Rider.

---

## 3. Tests — unit tests (no device needed)

```bash
dotnet test src/Tests/LoanCalculator.UnitTests/LoanCalculator.UnitTests.csproj
```

Runs everywhere (Windows, macOS, Linux) — no `.sh`/`.ps1` wrapper exists or is needed. Active
coverage: stamp duty bracket calculations, theme XAML key consistency, loan/affordability
guardrails. A solution-wide `dotnet test` runs this project but **skips** the UI suite in §4 (it's
opt-in via `UITEST_PLATFORM`), so it won't fail a CI run that never set up Appium.

---

## 4. Tests — UI tests (Appium, drives a real simulator/emulator)

One C# suite drives both platforms; tests address the UI by `AutomationId`, resolved per-platform
in `Infrastructure/`. The original runners (`run-uitests.sh`, `run-uitests-parallel.sh`) are macOS
zsh scripts covering both iOS and Android. **§4.1a/4.2a are their Android-only PowerShell ports**,
for running the Android half of the suite from Windows — there is still no way to run the iOS half
anywhere but macOS (iOS simulators don't exist on Windows). `run-android.ps1` (§2.2) is unrelated
to both: it only deploys the app, it doesn't start Appium or run tests.

### 4.1 One device at a time — `run-uitests.sh` (macOS, iOS + Android)

```bash
cd src/Tests/LoanCalculator.UITests
npm install && npm run drivers                              # first time only

./run-uitests.sh --ios                                       # iPhone 17 Pro simulator (iOS 26.5)
./run-uitests.sh --ios --device "iPad Pro 13-inch (M5)"       # named iOS simulator
./run-uitests.sh --android                                   # first available AVD
./run-uitests.sh --android --avd Medium_Phone_API_36.1        # named AVD
./run-uitests.sh --ios --no-build                             # reuse existing app bundle (fast path)
./run-uitests.sh --ios --filter "TestCategory=Smoke"           # only the Smoke category
./run-uitests.sh --ios --fresh                                # reinstall first, empty app data
./run-uitests.sh --android --no-build --filter "TestCategory=Smoke"
./run-uitests.sh --android --avd Medium_Phone_API_36.1 --fresh --filter "TestCategory=Smoke"
```

Combinable: `--device`/`--avd` + `--no-build` + `--filter` + `--fresh`, in any mix (device/avd is
platform-specific — don't pass `--device` with `--android` or `--avd` with `--ios`). `--shards` and
`--both` belong to the parallel runner (§4.2) and are rejected here with a pointer to it.

**`--no-build` tests whatever was built last** — see CLAUDE.md's stale-build warning before
re-diagnosing a failure that looks like the bug you just fixed. Compare mtimes:
```bash
stat -f '%Sm %N' -t '%F %T' src/LoanCalculator/bin/Debug/net10.0-android36.0/*-Signed.apk
stat -f '%Sm %N' -t '%F %T' <the file you changed>
```

Env overrides (mainly for `run-uitests-parallel.sh`, usable by hand too):

```bash
UITEST_SERIAL=emulator-5556 ./run-uitests.sh --android      # target one of several running emulators
UITEST_APPIUM_URL=http://127.0.0.1:4733 ./run-uitests.sh --ios   # non-default Appium port
UITEST_ARTIFACTS=/tmp/myrun ./run-uitests.sh --ios          # custom artifacts dir
UITEST_SHARD_INDEX=1 ./run-uitests.sh --android             # offset systemPort/wdaLocalPort
```

### 4.1a One Android emulator at a time, from Windows — `run-uitests-windows-android.ps1`

```powershell
cd src/Tests/LoanCalculator.UITests
pwsh ./run-uitests-windows-android.ps1                                   # first available AVD
pwsh ./run-uitests-windows-android.ps1 -Avd Medium_Phone_API_36.1         # named AVD
pwsh ./run-uitests-windows-android.ps1 -NoBuild                          # reuse existing APK (fast path)
pwsh ./run-uitests-windows-android.ps1 -Filter "TestCategory=Smoke"        # only the Smoke category
pwsh ./run-uitests-windows-android.ps1 -Fresh                            # reinstall first, empty app data
pwsh ./run-uitests-windows-android.ps1 -Avd Medium_Phone_API_36.1 -NoBuild -Fresh -Filter "TestCategory=Smoke"
```

Combinable: `-Avd` + `-NoBuild` + `-Fresh` + `-Filter`, in any mix. Direct Android port of §4.1 —
same build/install/animation-scale/stale-build logic, same env var overrides (`UITEST_SERIAL`,
`UITEST_APPIUM_URL`, `UITEST_ARTIFACTS`, `UITEST_SHARD_INDEX`), same `-NoBuild` staleness warning.
Runs via `pwsh` (PowerShell 7+) on Windows; needs Android SDK + emulator + a JDK 17+ (same
discovery search as `run-android.ps1`) and Node for the first-run Appium/driver install.

### 4.2 Sharded across several devices — `run-uitests-parallel.sh` (macOS, iOS + Android)

```bash
cd src/Tests/LoanCalculator.UITests
./run-uitests-parallel.sh --ios                              # 2 iOS shards (the default)
./run-uitests-parallel.sh --ios --shards 3
./run-uitests-parallel.sh --android                          # 2 Android shards
./run-uitests-parallel.sh --android --shards 2
./run-uitests-parallel.sh --both                              # iOS and Android concurrently, 2 shards each
./run-uitests-parallel.sh --ios --shards 2 --no-build
./run-uitests-parallel.sh --both --shards 3 --filter "TestCategory=Smoke"
```

Combinable: `--ios`/`--android`/`--both` + `--shards <n>` + `--no-build` + `--filter`. Must pick one
of `--ios`/`--android`/`--both`. Shards by **fixture**, not by test (fixtures hold per-class
`OneTimeSetUp` state); if `--shards` exceeds the fixture count it's capped down automatically.

Default is 2 shards deliberately — see the long comment at the top of the script: a stressed
simulator stops completing animations before it helps to add more, and the first lever
(`UITEST_WDA_CONNECTION_TIMEOUT_SECONDS`, 60s) already recovers more wall-clock than 3× sharding.
Measure at 2 before raising it.

- iOS: clones `iPhone 17 Pro` (or `UITEST_DEVICE`) once per shard, named `LoanCalc-Shard<N>`.
- Android: boots several instances of one AVD (`UITEST_AVD`, else the first available) with
  `-read-only`, one serial per shard.
- Tail a specific shard's log while it runs: `tail -f TestResults/uitest-<platform>-shard<N>/shard.log`

### 4.2a Sharded across several Android emulators, from Windows — `run-uitests-parallel-windows-android.ps1`

```powershell
cd src/Tests/LoanCalculator.UITests
pwsh ./run-uitests-parallel-windows-android.ps1                          # 2 shards (the default)
pwsh ./run-uitests-parallel-windows-android.ps1 -Shards 3
pwsh ./run-uitests-parallel-windows-android.ps1 -Shards 2 -NoBuild
pwsh ./run-uitests-parallel-windows-android.ps1 -Filter "TestCategory=Smoke"
pwsh ./run-uitests-parallel-windows-android.ps1 -Shards 3 -NoBuild -Filter "TestCategory=Smoke"
```

Combinable: `-Shards <n>` + `-NoBuild` + `-Filter`, in any mix. Android-only port of §4.2 — no
`-Both`/iOS option, since there is nothing to shard it against on Windows. Same fixture-discovery,
build-once, and per-shard-serial logic as the macOS script; launches each shard as its own `pwsh`
child process (via `Start-Process`, one real OS process per shard — not a PowerShell job) so each
shard's actual `dotnet test` exit code is what determines PASS/FAIL.

Tail a specific shard's log while it runs:
```powershell
Get-Content TestResults\uitest-android-shard0\shard.log -Wait
```

### 4.4 Saved loans, Compare, and the store screenshots

Everything here runs from `src/Tests/LoanCalculator.UITests`. **Build first** (omit `--no-build`) the
first time after pulling these changes: the new screens only exist in a fresh build, and
`--no-build` would test the old one (see the staleness check in §4.1).

**The new tests** — `SavedLoansTests`, category `SavedLoans` (7 cases, see TEST-CASES.md §2c):

```bash
# iPhone
./run-uitests.sh --ios --filter "TestCategory=SavedLoans"
# iPad (tablet layout)
./run-uitests.sh --ios --device "iPad Pro 13-inch (M5)" --filter "TestCategory=SavedLoans"
# Android phone
./run-uitests.sh --android --avd Medium_Phone_API_36.1 --filter "TestCategory=SavedLoans"
# Android 10" tablet — list your AVDs, pick the tablet one
emulator -list-avds
./run-uitests.sh --android --avd <tablet-avd-name> --filter "TestCategory=SavedLoans"

# Windows, Android only
pwsh ./run-uitests-windows-android.ps1 -Avd Medium_Phone_API_36.1 -Filter "TestCategory=SavedLoans"
pwsh ./run-uitests-windows-android.ps1 -Avd <tablet-avd-name> -Filter "TestCategory=SavedLoans"

# one case
./run-uitests.sh --ios --no-build --filter "Name=CompareNamesTheCheaperLoanInItsHeadline"
```

Everything else that touches the Loan tab was re-checked against the new hero card, so also run the
regular suites on each device: `--filter "TestCategory=Smoke"`, then `--filter "TestCategory=Calculation"`
and `--filter "TestCategory=EdgeCase"` (add `-Filter` in the PowerShell form).

**Store screenshots** — `StoreScreenshots`, category `Store`. Point `UITEST_ARTIFACTS` at the folder
`make_store_images.py` reads, so the files land in place with the right names
(`<Prefix>-default-NN-name.png`):

```bash
CAPS="$PWD/../../../Resources/Images/Screenshots/Captures"

# iPhone 6.9"
UITEST_ARTIFACTS="$CAPS/ios-iphone-6.9"  ./run-uitests.sh --ios --device "iPhone 17 Pro Max" --filter "TestCategory=Store"
# iPad 13"
UITEST_ARTIFACTS="$CAPS/ios-ipad-13"     ./run-uitests.sh --ios --device "iPad Pro 13-inch (M5)" --filter "TestCategory=Store"
# Android phone
UITEST_ARTIFACTS="$CAPS/android-phone"   ./run-uitests.sh --android --avd Medium_Phone_API_36.1 --filter "TestCategory=Store"
# Android 10" tablet (new folder; make_store_images.py has no 'android-tablet' device entry yet)
UITEST_ARTIFACTS="$CAPS/android-tablet-10" ./run-uitests.sh --android --avd <tablet-avd-name> --filter "TestCategory=Store"
```

Windows (Android only): `$env:UITEST_ARTIFACTS = "<repo>\Resources\Images\Screenshots\Captures\android-phone"` then
`pwsh ./run-uitests-windows-android.ps1 -Avd Medium_Phone_API_36.1 -Filter "TestCategory=Store"`.

What the fixture now captures, beyond the old set: `default-23-my-loans` and `default-24-compare`
(it seeds two saved loans, "Variable 6.10%" and "Fixed 5.25%", and leaves the live loan at 6.10% so
Compare has a clear cheaper side), plus `landscape-01…04` from a separate `CaptureLandscape` test that
rotates the device and **always rotates back**. If rotation is unsupported it is reported as ignored,
not failed. `CaptureOtherThemes` is iOS-only. Read `store-report.txt` in the same folder for anything
it could not reach.

Then build the images (new heroes `compare` and `myloans` are already in `make_store_images.py`;
a missing capture is reported and skipped):

```bash
cd ../../../Resources/Images/Screenshots
python3 make_store_images.py iphone ipad android -s 1,2
```

Not built yet: the Android tablet device entry, landscape layouts and the 1024×500 feature graphic
(plan/ThirdImprovement/README.md §4).

### 4.5 Troubleshooting: iOS session will not start (`ECONNREFUSED 127.0.0.1:8100`)

Symptom: every test fails in `OneTimeSetUp` with `Could not start an Appium session on iOS` /
`Unable to start WebDriverAgent session … connect ECONNREFUSED 127.0.0.1:8100`. WebDriverAgent (WDA)
was built but never started listening, so this is a driver/OS problem, not an app one. Typical trigger:
moving to a newer Xcode / iOS simulator runtime than the installed `xcuitest` driver supports.

```bash
cd src/Tests/LoanCalculator.UITests
export APPIUM_HOME=./.appium

# 1. Update the iOS driver within the same major (13.x is flagged "potentially unsafe" - try last)
npx appium driver list --updates
npx appium driver update xcuitest

# 2. Clear the stale WDA build (first run afterwards rebuilds it - several minutes, not hung)
rm -rf ~/Library/Developer/Xcode/DerivedData/WebDriverAgent-*

# 3. Make sure nothing holds the Appium or WDA ports
lsof -i :4723 -i :8100

# 4. Retry (--no-build if the app is already built)
./run-uitests.sh --ios --no-build --filter "TestCategory=Smoke"
```

Still failing: run `npm run start` in one terminal and the test in another, and read the WDA error in the
server output. Also check `xcodebuild -version` and `xcrun simctl list devices available`; see
`TROUBLESHOOTING.md` ("iOS: WebDriverAgent fails or takes forever").

### 4.3 Reading results

- `src/Tests/LoanCalculator.UITests/README.md` — setup, running, architecture, writing a test
- `src/Tests/LoanCalculator.UITests/TEST-CASES.md` — every test case: objective, steps, expected
  result, how to run it alone on each platform, what to check when it fails
- `src/Tests/LoanCalculator.UITests/TROUBLESHOOTING.md` — **read before debugging a failure**;
  organised by symptom

---

## 5. Playground (PDF generation dry-run, no device needed)

```bash
dotnet run --project src/LoanCalculator.Playground/LoanCalculator.Playground.csproj
```

---

## 6. Publish / release builds

The two **current** publish scripts live under `src/LoanCalculator/` and resolve their target
framework from the csproj dynamically, so they track whatever version CLAUDE.md's build commands
use without edits. The `Build/` scripts are older (`net9.0-ios`, `net9.0-windows10.0.19041.0`,
hardcoded signing identity) — treat those as legacy/reference, not as the current release path,
unless you've specifically updated them to match the current `net10.0` targets.

### 6.1 Android — `publish-android-loancalc.ps1` (current, cross-platform via `pwsh`)

```powershell
cd src/LoanCalculator
pwsh ./publish-android-loancalc.ps1
```

No flags — discovers the Android target framework from the csproj, locates Java and the Android
SDK, runs `dotnet publish -c Release`, and prints the path to the signed `.aab` for the Play Store.

### 6.2 iOS — `publish-ios-loancalc.sh` (current, macOS only — iOS publishing requires a Mac)

```bash
cd src/LoanCalculator
./publish-ios-loancalc.sh
```

No flags — discovers the iOS target framework from the csproj, verifies Xcode command-line tools,
runs `dotnet publish -c Release`.

### 6.2a Android — verify a Release + R8 build on the emulator (macOS/Linux)

R8 is on for every Android **Release** build (`AndroidLinkTool=r8` in `LoanCalculatorMaui.csproj`, keep
rules in `src/LoanCalculator/Platforms/Android/proguard.cfg`). R8 shrinks the **Java/DEX** side only
(it does **not** obfuscate unless `AndroidR8ObfuscationMode` is set - see 6.2b); managed trimming is a separate setting. Because it can strip or rename a Java class that
only reflection reaches, **run this before every Play upload** and after any Android NuGet upgrade
(especially `Plugin.InAppBilling` and `Sentry`).

A Release build is an `.aab`, which an emulator cannot install, so build a Release **APK** with the
same settings for the test and keep the `.aab` for the store.

```bash
cd src/LoanCalculator
ADB=~/Library/Android/sdk/platform-tools/adb      # adb is not on PATH by default
$ADB devices                                      # an emulator must be listed

# 1. Release APK, same R8 settings the csproj gives the AAB (~4 min)
dotnet build LoanCalculatorMaui.csproj -f net10.0-android36.0 -c Release \
  -p:AndroidPackageFormat=apk -p:EmbedAssembliesIntoApk=true
APK=bin/Release/net10.0-android36.0/com.pj.loan.afford.calc-Signed.apk
ls -la "$APK"                                     # mtime must be NOW, not an older build

# 2. Install. A debug-signed install blocks it (INSTALL_FAILED_UPDATE_INCOMPATIBLE):
#    uninstall first - this wipes the app's data on the emulator only.
$ADB install -r "$APK" || { $ADB uninstall com.pj.loan.afford.calc; $ADB install "$APK"; }

# 3. Launch and look for a crash
$ADB logcat -c
$ADB shell monkey -p com.pj.loan.afford.calc -c android.intent.category.LAUNCHER 1
sleep 20
$ADB shell pidof com.pj.loan.afford.calc          # a PID means it is alive
$ADB logcat -d -b crash                           # must be empty
$ADB exec-out screencap -p > /tmp/launch.png      # a blank dark screen can just be slow - re-shoot after 10 s
```

Then drive it by hand and tick off each path R8 could break:

1. Fresh install shows the first-launch **disclaimer**; Accept opens the **Loan Details** page. Close it.
2. Visit **Loan, Budget, What If, Settings**; on each open the lazy bodies (Budget ▸ Expenses / Asset
   costs / Summary, What If ▸ Projection / Insights, Settings expanders and Disclaimer / Privacy).
3. **Billing:** trigger the premium prompt and Restore purchases. `TESTING_PREMIUM_OVERRIDE = true`
   can hide the prompt entirely, so a real check needs it off.
4. **Sentry:** confirm it initialises and no `io.sentry` class errors appear in logcat.
5. Save an income and an expense; relaunch and confirm the data persisted.

A crash that mentions `ClassNotFoundException`, `NoSuchMethodError` or `NoClassDefFoundError` is R8
stripping something. Add `-keep class <package>.** { *; }` to `proguard.cfg` and rebuild.

**Checks on the store build (the `.aab`):**

```bash
dotnet build LoanCalculatorMaui.csproj -f net10.0-android36.0 -c Release   # -> *.aab (~4 min)
ls -la bin/Release/net10.0-android36.0/*-Signed.aab
ls -la bin/Release/net10.0-android36.0/mapping.txt     # R8 mapping - see below
grep -c " -> " bin/Release/net10.0-android36.0/mapping.txt    # ~220,000 means R8 ran
grep -E "^io\.sentry\.Sentry |^com\.android\.billingclient\.api\.BillingClient " \
  bin/Release/net10.0-android36.0/mapping.txt          # "X -> X:" = kept, not renamed
```

**Upload `mapping.txt` with the AAB** (Play Console ▸ the release ▸ deobfuscation file) and to Sentry.
It changes on every build, so use the one produced alongside the exact AAB you upload — without it,
Java-side crash stacks are unreadable. Also confirm `ApplicationVersion` is higher than the last
upload; Play rejects a reused version code.

Gotchas hit while setting this up:

- `NETSDK1005 ... no target for 'net10.0-android36.1'`: the csproj targets `android36.0`. Pass
  `-f net10.0-android36.0` and run `dotnet restore LoanCalculatorMaui.csproj --force` once.
- `--no-build` style staleness applies here too: check the APK mtime against your last change.
- `AndroidEnableMultiDex` is not needed (min SDK 24); the AAB packages as two DEX files without it.

### 6.2b Android — prove R8 actually did something (shrink vs obfuscate), Plan A / Plan B

**R8 on is not the same as R8 obfuscating.** `AndroidLinkTool=r8` alone shrinks but leaves every name
intact: `AndroidR8ObfuscationMode` defaults to `disabled`, which puts `-dontobfuscate` into
`obj/Release/net10.0-android36.0/proguard/proguard_xamarin.cfg`. Measured on this app (2026-12-10):

| Mode | Classes renamed | Members renamed | Build result |
|---|---|---|---|
| `disabled` (default) | 18 of ~10,285 | ~0 | launches, tabs OK |
| `private-members` | 501 of ~10,260 | ~63,000 | launches, tabs cycled OK, crash buffer empty |

Only these two values exist; anything else fails the build with `XA1050`. `private-members` is as
far as the .NET Android SDK goes — class names are mostly kept, so Play Console's DEX obfuscation
figure improves but will not reach 100%.

- **Plan A — turn obfuscation on** (the one that moves the Play Console number). Add to the Release
  Android block in `LoanCalculatorMaui.csproj`:
  `<AndroidR8ObfuscationMode>private-members</AndroidR8ObfuscationMode>`.
  Then run the full 6.2a checklist (billing + Sentry especially) before uploading, and upload the new
  `mapping.txt` — names are now genuinely scrambled, so crash stacks need it. To trial without editing
  the csproj, add `-p:AndroidR8ObfuscationMode=private-members` to the 6.2a APK build.
- **Plan B — shrink only** (what the csproj has today). Lowest risk: nothing is renamed, so the
  keep rules in `proguard.cfg` barely matter and stacks stay readable. The Play Console obfuscation
  recommendation stays open. Reasonable because the app's own logic is C#/.NET, not Java; only the
  Java glue and the billing/Sentry/AndroidX libraries are in the DEX.
- **If Plan A breaks something**, fall back to Plan B by deleting the property (do not add rules
  blindly): read the logcat crash, find the class, add `-keep class <it> { *; }` to `proguard.cfg`,
  rebuild. Only keep the Plan A property once it is clean.

**How to validate what a build actually contains** (run after every R8 setting change; the mapping
checks are fast, the DEX ones need the APK from 6.2a):

```bash
cd src/LoanCalculator/bin/Release/net10.0-android36.0

# 1. Was obfuscation requested? (0 = obfuscation is ON; 1 = -dontobfuscate present, i.e. OFF)
grep -c dontobfuscate ../../../obj/Release/net10.0-android36.0/proguard/proguard_xamarin.cfg

# 2. How much was renamed? "renamed" is what Play Console is measuring (18 = off, ~500 = private-members)
awk '/ -> /&&!/^ /{split($0,a," -> "); b=a[2]; sub(/:$/,"",b); t++; if(a[1]!=b) n++} END{print "classes",t,"renamed",n+0}' mapping.txt

# 3. Did the keep rules hold? Both must print "X -> X:" (same name both sides)
grep -E "^io\.sentry\.Sentry |^com\.android\.billingclient\.api\.BillingClient " mapping.txt

# 4. What is really in the DEX? (reads the APK, not R8's own report)
rm -rf /tmp/apkx && mkdir /tmp/apkx && unzip -oq com.pj.loan.afford.calc-Signed.apk 'classes*.dex' -d /tmp/apkx
for f in /tmp/apkx/classes*.dex; do ~/Library/Android/sdk/build-tools/36.1.0/dexdump -f $f | grep "Class descriptor" ; done > /tmp/apkx/all.txt
wc -l < /tmp/apkx/all.txt                                 # total classes in the DEX
grep -c "Lcom/android/billingclient" /tmp/apkx/all.txt    # billing present (~212)
grep -c "Lio/sentry" /tmp/apkx/all.txt                    # sentry present (~1,184)
grep -c "Lcrc64" /tmp/apkx/all.txt                        # .NET callable wrappers survived (~278)
```

If check 4's `crc64` count is 0 or far lower than before, R8 stripped the callable wrappers that let
Java call back into C# — expect a crash on the first screen.

**Tooling notes** (what worked and what did not here):

- `dexdump` (build-tools, native) works. **`apkanalyzer` did not** — it was killed with exit 137
  (out of memory) on JDK 27 and on JDK 21 (`JAVA_HOME=/opt/homebrew/opt/openjdk@21`) alike. If you
  want it, give it a bigger heap (`export JAVA_OPTS=-Xmx4g`, untested) or just use `dexdump`.
- `bundletool` is not installed; the DEX of the `.aab` is under `base/dex/` if you need to inspect it
  (`unzip -l <aab> 'base/dex/*'`). The APK and AAB come from the same R8 run, so checking the APK is enough.
- Build times are ~4 minutes each, so batch what you want to change before building.

### 6.2c Android — something is wrong on a real device after an R8 build: investigate, then choose a plan

Nothing in this section has been run against a failing build — it is the procedure to follow, written
from how the tools behave. Where a command is unverified here it says so. Everything in 6.2a/6.2b was
only ever exercised on the emulator; a real device can differ (different Android version, vendor
skin, Play-signed install, real Play Billing, slower storage).

**Rule zero: do not ship R8 to production first.** Put the AAB on the Play **internal testing** track
(or closed testing), install it *from the Play Store on a real device*, and run the 6.2a checklist
there. That is the only way to exercise the Play-signed build and real billing. When it does go to
production, use a **staged rollout** (e.g. 5-10%) and watch Android vitals before widening. A staged
rollout can be halted from the Play Console; a full rollout cannot be recalled, only superseded.

#### Step 1 — Capture evidence before changing anything

Connect the device with USB debugging on (`$ADB devices` must list it; use `-s <serial>` if the
emulator is also running).

```bash
ADB=~/Library/Android/sdk/platform-tools/adb
$ADB logcat -c                                     # clear, then reproduce the problem
$ADB logcat -b crash -d > /tmp/crash.txt           # Java crashes - the most useful buffer
$ADB logcat -d > /tmp/full.txt                     # everything, for context around the failure
$ADB shell pidof com.pj.loan.afford.calc           # empty = process died
$ADB shell dumpsys package com.pj.loan.afford.calc | grep -E "versionName|versionCode|signatures"
$ADB bugreport /tmp/bugreport.zip                  # last resort; large, slow, but complete
```

Also gather from outside the device:
- **Sentry** — the crash event and its breadcrumbs (managed C# stack lives here; Java frames need
  the mapping file uploaded, see 6.2a).
- **Play Console ▸ Android vitals ▸ Crashes and ANRs** — Java stacks arrive **obfuscated** unless
  that release's `mapping.txt` was uploaded.
- **Play Console ▸ Pre-launch report** — Google runs the build on real devices and reports crashes.
- Record: device model, Android version, install source (Play vs `adb`), whether it is a fresh
  install or an update, and exactly which screen/action triggered it.

#### Step 2 — Read the stack (deobfuscate if Plan A is on)

With `private-members` the Java frames will contain scrambled names. Map them back using the
`mapping.txt` **from the exact build that is on the device** (it changes every build):

```bash
# retrace ships with the SDK command-line tools; needs a JDK (use openjdk@21)
export JAVA_HOME=/opt/homebrew/opt/openjdk@21 PATH=/opt/homebrew/opt/openjdk@21/bin:$PATH
~/Library/Android/sdk/cmdline-tools/latest/bin/retrace mapping.txt /tmp/crash.txt
```

(`retrace` is present in the SDK here but was not run in this session. If it is killed like
`apkanalyzer` was — exit 137 — try `export JAVA_OPTS=-Xmx4g`.) If the mapping is lost, the stack
cannot be reliably recovered — which is why the mapping must be archived with every upload.

#### Step 3 — Classify the symptom

| Symptom in the log | Likely cause | Go to |
|---|---|---|
| `ClassNotFoundException`, `NoClassDefFoundError` | R8 removed a Java class that something reaches by name | Plan 1 |
| `NoSuchMethodError`, `NoSuchFieldError`, `AbstractMethodError` | R8 removed or renamed a member used via reflection or JNI | Plan 1 (or Plan 3 if it is Plan A obfuscation) |
| Crash in `io.sentry` / Sentry init, or no events arriving | Sentry's Java side stripped or renamed | Plan 1 |
| Billing: purchase sheet never opens, `BillingClient` errors, `Method ... not found` | Billing classes stripped/renamed, or a real-device-only Play Billing problem | Plan 1, then check it is not an environment problem (Play account, test track, licence testers) |
| Dies at launch, blank dark screen forever, no Java exception | Not necessarily R8 — see "Not R8" below | Plan 5 first |
| `java.lang.NullPointerException` in a callable wrapper (`crc64...`) or `Java.Interop` errors | A .NET-to-Java binding wrapper was stripped | Plan 1 |
| Only fails on the Play-installed build, fine via `adb install` | Play re-signs and (for AAB) splits the app; a split-specific or signing-specific issue | Plan 4 |
| Behaviour wrong but no crash (text/colours/layout) | Almost never R8 — Java glue only; look at XAML/theme changes | Not R8 |

**Not R8** (rule these out first — each has cost real time in this repo): a stale build/APK
(compare mtimes), device animation scales at 0 (`animator_duration_scale` — see CLAUDE.md), a
corrupted `namevaluedata.json` (CLAUDE.md, *Data Persistence*), and a recent XAML change that
throws `XamlParseException` at load. **Fastest discriminator:** install the *same code* built
without R8 (Plan 5). Same failure without R8 means R8 is innocent.

#### Plan 1 — Add a keep rule (preferred; keeps R8 on)

1. Retrace the stack (Step 2) to get the **real** class name.
2. Add a rule to `src/LoanCalculator/Platforms/Android/proguard.cfg`. Start narrow:
   `-keep class com.example.TheClass { *; }`; widen to the package (`-keep class com.example.** { *; }`)
   only if the next failure names a sibling class — and for third-party libraries the package-wide
   form is usually correct, as already done for billing and Sentry.
3. Rebuild (6.2a), confirm the class now maps `X -> X:` in `mapping.txt` (6.2b check 3), re-test the
   exact failing path on the device. Repeat until clean; expect one or two rounds, not ten — if it
   keeps finding new classes, step back to Plan 2.

#### Plan 2 — Turn obfuscation off, keep shrinking (A → B)

Use when Plan A is on and failures are rename-related, or Plan 1 keeps uncovering new classes.
Delete `<AndroidR8ObfuscationMode>` from the csproj (default `disabled` restores `-dontobfuscate`).
Names are intact again, so stacks are readable and keep rules matter far less. The Play Console
obfuscation recommendation stays open — an acceptable cost for a working app. Rebuild and re-verify
with 6.2b check 1 (it should print 1).

#### Plan 3 — Turn R8 off entirely

Use when shrinking itself breaks things and Plan 1 is not converging. Remove
`<AndroidLinkTool>r8</AndroidLinkTool>` (and the `ProguardConfiguration` item) from the csproj's
Release Android block, returning to the setup before this work. Costs: bigger DEX, and the Play
Console DEX recommendation stays open. Do not delete `proguard.cfg`; it is inert without R8 and
saves rewriting it later.

#### Plan 4 — Play-only failures (works via `adb`, breaks from the Store)

Suspect the AAB/split path, not R8's logic. Reproduce locally with the store artefact: build the
`.aab`, generate a device-specific APK set with `bundletool` (**not installed here** — download it
from the bundletool GitHub releases; `bundletool build-apks --bundle=<aab> --output=app.apks
--ks=<keystore> ...` then `install-apks`; exact signing flags are not verified in this repo), and
install that. If it breaks only there, compare the `.aab`'s `base/dex/` and `mapping.txt` with the
APK's (they come from the same R8 run, so differences point at packaging, not R8).

#### Plan 5 — Prove or clear R8 in one step

Build the identical commit twice and install each on the same device:

```bash
cd src/LoanCalculator
# with R8 (csproj as committed)
dotnet build LoanCalculatorMaui.csproj -f net10.0-android36.0 -c Release -p:AndroidPackageFormat=apk -p:EmbedAssembliesIntoApk=true
# without R8 - override the property on the command line, no file edits
dotnet build LoanCalculatorMaui.csproj -f net10.0-android36.0 -c Release -p:AndroidPackageFormat=apk -p:EmbedAssembliesIntoApk=true -p:AndroidLinkTool=
```

(The empty `AndroidLinkTool` override is the standard way to switch R8 off for one build; it was
not run here — if it errors, set the csproj property out and rebuild instead.) Failure only in the
R8 build = R8 (Plans 1-3). Failure in both = not R8; stop editing keep rules.

#### Plan 6 — Stop the bleeding in production

- **Halt the staged rollout** in Play Console ▸ Release ▸ the release ▸ *Halt rollout*.
- Ship a fix as a **new version code** (`ApplicationVersion` must increase; Play will not accept a
  reused code, and you cannot roll back to a lower one). The fix is usually Plan 2 or 3 as a
  one-line csproj change, which is why those are small on purpose.
- **Archive `mapping.txt` and the signed `.aab` for every upload** (e.g. next to the release notes).
  Without that exact mapping, a crash report from that build can never be read.

#### What to record afterwards

Add the real cause to the *Platform Gotchas* section of `CLAUDE.md` (symptom, root cause, the keep
rule or plan that fixed it, and what was tried first that did not work) — failures here are rare,
expensive to diagnose, and look identical to unrelated launch problems.

### 6.3 Legacy / reference scripts under `Build/`

```bash
Build/publish-ios.sh                      # older iOS publish; hardcoded signing identity/profile — net9.0-ios
pwsh Build/package-uwp-app.ps1            # UWP packaging via msbuild — net9.0-windows10.0.19041.0
pwsh Build/publish-ios-from-windows.ps1 -MacUsername "<name>" -MacIP "<ip>" -AppleIDUsername "<apple-id>"
pwsh Build/publish-ios-from-windows.ps1 -MacUsername "<name>" -MacIP "<ip>" -AppleIDUsername "<apple-id>" -Stages "Build"
pwsh Build/publish-ios-from-windows.ps1 -MacUsername "<name>" -MacIP "<ip>" -AppleIDUsername "<apple-id>" -Stages "Copy","Deploy"
```

`publish-ios-from-windows.ps1` builds the IPA on Windows, copies it to a Mac over SSH, then runs
`Build/mac-upload-script.sh <ipa-path> <apple-id> <password>` on the Mac to upload via `altool`.
Needs: OpenSSH client on Windows, Remote Login enabled on the Mac, and (for passwordless use)
SSH keys set up between the two machines. `-Stages` takes any subset of `Build`, `Copy`, `Deploy`
to resume a partial run.

---

## 7. Known gaps (as of 2026-10-09)

- **No way to run the iOS half of the UI suite from Windows** — not fixable, iOS simulators don't
  exist outside macOS. The Android half now has Windows PowerShell ports (§4.1a, §4.2a).
- The two Windows ports (`run-uitests-windows-android.ps1`, `run-uitests-parallel-windows-android.ps1`)
  were written by porting the macOS scripts' Android-only logic line-for-line, but have not been
  run on an actual Windows machine yet — exercise them there before trusting a failure as a real
  regression rather than a porting bug.
- `Build/publish-ios.sh` and `Build/package-uwp-app.ps1` target `net9.0-*`, one version behind the
  `net10.0-*` targets the rest of the repo now builds against (see `global.json`).
