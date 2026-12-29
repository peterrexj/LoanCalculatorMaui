# Manual store screenshots: what to do, where, and when

Use this when the automated run (`run-uitests.sh --filter "TestCategory=Store"`) is not working, for
example when WebDriverAgent will not start on a new Xcode. You take raw screenshots by hand; the script
`make_store_images.py` adds the device frame, a clean 9:41 status bar and the headline.

You capture **raw screens only**. Do not frame them or crop them.

---

## 1. Devices

| Store listing | Capture on | Raw size | Save into `Captures/` | File prefix |
|---|---|---|---|---|
| iPhone 6.9" | iOS Simulator: **iPhone 18 Pro Max** | 1320 x 2868 | `ios-iphone-6.9/` | `iOS-` |
| iPad 13" | iOS Simulator: **iPad Pro 13-inch (M5)** | 2064 x 2752 | `ios-ipad-13/` | `iOS-` |
| Android phone | Android emulator, e.g. `Medium_Phone_API_36.1` | 1080 x 2160 or similar | `android-phone/` | `Android-` |
| Android 10" tablet | **No capture needed.** Reuses the iPad shots | none | none | none |

Check the raw size once: take one shot and run `sips -g pixelWidth -g pixelHeight <file>.png`. If the
iPhone is not 1320 x 2868, use a different simulator, because the frame is sized for that.

Do the iPhone first. It has the most images (14, of which 10 are for the store). The iPad needs 8 and Android phone needs 10.

---

## 2. Before you start (once per device)

1. Start the app: `cd src/LoanCalculator && ./run-ios.sh --device "iPhone 18 Pro Max"`.
   For the iPad use `./run-ios.sh --ipad`. For Android use `pwsh ./run-android.ps1`.
2. Use the **Dark** theme (the default) and the default font (Lato). The script reads the "default"
   set, so do not change either.
3. **iOS only:** press **Shift+Cmd+K** in Simulator to connect the hardware keyboard, so you can type.
4. Accept the disclaimer. Close the first-run wizard if it opens (Cancel).
5. Rotate nothing. Everything here is portrait.
6. Turn off anything that makes the screen look like a test device: no keyboard showing, no
   half-typed fields, no error banners.

### 2.1 Enter the data, in this order

The charts look empty without data.

**Loan tab.** Tap the ⚡ button (or the asset figure) to open Loan details, then enter:

| Field | Value |
|---|---|
| Asset price | 600,000 |
| Deposit | 100,000 |
| Loan amount | 500,000 |
| Interest rate | 6.1 |
| Term | 30 years |

Tap Apply or Done.

**Budget tab ▸ Income tab.** Tap **+** and add each as monthly:

| Name | Amount |
|---|---|
| Salary | 7800 |
| Freelance | 1400 |
| Rental | 950 |

**Budget tab ▸ Expenses tab.** Add each as monthly:

| Name | Amount |
|---|---|
| Groceries | 950 |
| Utilities | 340 |
| Transport | 420 |
| Insurance | 290 |
| Subscriptions | 85 |
| Dining | 380 |
| Childcare | 600 |

Delete any leftover rows from earlier test runs, such as `SeedIncome…`. Their names would show in the images.

### 2.2 Save two loans (for the "My loans" and "Compare" shots)

1. Loan tab: set the interest rate to **6.1**. Open **My loans**, tap **Save current**, and name it
   `Variable 6.10%`. Close.
2. Set the rate to **5.25**. Open My loans, save as `Fixed 5.25%`. Close.
3. Set the rate **back to 6.1**. The live loan must differ from the newest saved one, so Compare has a
   clearly cheaper side.

---

## 3. How to take a screenshot

| Platform | How | Notes |
|---|---|---|
| iOS Simulator | **Cmd+S**, or `xcrun simctl io booted screenshot ~/Desktop/<name>.png` | The terminal form lets you name it directly. |
| Android emulator | `adb exec-out screencap -p > <name>.png` | Or the camera icon in the emulator toolbar. |

Before each shot: the keypad is down, no field is focused, no popup is open, and the page has settled.
For lists and charts, wait about 2 seconds so animations finish.

**Name each file exactly as in the table below.** The script finds files by name and skips any it can't find.

---

## 4. The shots, in the order to take them

Take them in this order; each one is one tap from the previous.

| # | Where to go | Wait for | Save as (iPhone / iPad prefix `iOS-`; Android `Android-`) | iPhone | iPad | Android |
|---|---|---|---|:-:|:-:|:-:|
| 1 | **Loan** tab ▸ **Asset** tab | Hero card and the three figures (asset, deposit, loan) visible | `default-01-loan.png` | ✓ | ✓ | ✓ |
| 2 | **Loan** tab ▸ **Amortisation** tab | Schedule table or chart rendered | `default-02-schedule.png` | ✓ | ✓ | ✓ |
| 3 | **Budget** tab ▸ **Summary** tab | Totals and the chart populated | `default-05-budget-summary.png` | ✓ | ✓ | ✓ |
| 4 | **What If** tab ▸ **Answer** tab | The affordability answer and its chart | `default-06-whatif-answer.png` | ✓ | ✓ | ✓ |
| 5 | **What If** tab ▸ **Projection** tab | Summary figures and the chart | `default-07-whatif-projection.png` | ✓ | ✓ | ✓ |
| 6 | **What If** tab ▸ **Scenarios** tab | The list of nine scenarios, at the top of the list | `default-10-whatif-scenarios.png` | ✓ | ✓ | ✓ |
| 7 | Scenarios ▸ tap **Rate change** | Scenario page title and outcome figures (not dashes) | `default-11-scenario-rate-change.png` | ✓ | ✓ | ✓ |
| 8 | Close it, then Scenarios ▸ tap **Stress test** | Result figures filled in | `default-18-scenario-stress-test.png` | ✓ | | ✓ |
| 9 | Close it. **Loan** tab ▸ open **My loans** | Both saved loans in the list | `default-23-my-loans.png` | ✓ | | ✓ |
| 10 | My loans ▸ **Compare** | Plan A vs Plan B with a clear cheaper side | `default-24-compare.png` | ✓ | ✓ | ✓ |
| 11 | **Budget** tab ▸ **Income** tab | Your three income rows listed | `default-03-budget-income.png` | ✓ | | |
| 12 | **What If** tab ▸ **Scenarios** ▸ tap **Extra repayment**, then close it | Outcome figures filled in | `default-12-scenario-extra-repayment.png` | ✓ | | |
| 13 | Scenarios ▸ tap **Lump sum**, then close it | Outcome figures filled in | `default-15-scenario-lump-sum.png` | ✓ | | |
| 14 | **Settings** tab | Top of the Settings page | `default-22-settings.png` | ✓ | | |

Shots 1 to 10 are for the store listings. Shots 11 to 14 are used only by the promo video (section 5a), so
take them on the iPhone only. The video also draws its Compare and PDF scenes itself, so it needs no capture for those.

Full file name = prefix + name, for example `iOS-default-01-loan.png` or `Android-default-01-loan.png`.

For the **iPad** the script uses the tablet set, which is #1, 2, 3, 4, 5, 6, 7 and 10. Shot 8 and shot 9
are not used for it.

Close a scenario page with its back or close button before opening another.

---

## 5. Put the files in place and build

```bash
cd Resources/Images/Screenshots

# iPhone
mv ~/Desktop/iOS-default-*.png Captures/ios-iphone-6.9/
# iPad (after capturing on the iPad simulator)
mv ~/Desktop/iOS-default-*.png Captures/ios-ipad-13/
# Android phone
mv ~/Desktop/Android-default-*.png Captures/android-phone/
```

Move the files for one device before capturing the next, because the iPhone and iPad shots share the
`iOS-` prefix and would overwrite each other on the Desktop.

Then build the store images:

```bash
python3 make_store_images.py iphone ipad android -s 1,2
python3 make_store_images.py tablet10 -s 1,2      # Android 10" tablet, from the iPad shots
```

- Run it as you go. It prints `missing <file>, skipped` for anything not captured yet.
- `-s 1,2` selects styles 1 (classic) and 2 (panorama). Run `python3 make_store_images.py --list` to see
  every style.
- Output goes to the folders under `Store/`. See `README.md` ("Part 2") for the layout.

---

## 5a. Update the promo assets

Do this **after** section 5, because the promo assets are built from the same captures. All commands run from
this folder (`Resources/Images/Screenshots`). Install Pillow once: `pip3 install pillow`.

| Asset | Built from | Command | Output |
|---|---|---|---|
| Play feature graphic (1024 x 500) | Drawn from scratch; words and figures are the `COPY` / `CARD` dicts at the top of `make_feature_graphic.py` | `python3 make_feature_graphic.py` | `Store/feature-graphic/` |
| Android 10" tablet images | The **iPad** captures | `python3 make_store_images.py tablet10 -s 1` and `tablet10l -s 21,22` | `Store/android-tablet-10/`, `Store/android-tablet-10-landscape/` |
| Promo video (HTML, 16:9 and 9:16) | The **iPhone** captures, `Captures/ios-iphone-6.9/iOS-default-<stem>.png` | `python3 make_promo_video.py` | `Store/promo/16x9/index.html`, `Store/promo/9x16/index.html`, and `Store/promo/assets/*.webp` (already WebP) |
| Website user guide images | The guide captures, `Captures/ios-iphone-6.9-guide/` (a separate set, `iOS-guide-NN-name.png`) | `python3 make_guide_images.py` | Framed `.webp` files in `../../../../YourSimpleAppsPages/images/loanaffordcalc/guide/` |

Notes:

- **Promo video:** run `python3 make_promo_video.py --list` to see which captures each scene needs. A scene with
  a missing capture is skipped with a warning, so shots 9 and 10 (My loans, Compare) matter here. Preview it by
  opening `index.html` in a browser: Space pauses, arrow keys change scene, F is fullscreen. For a real MP4 with
  music, use section 5b (`make_promo_mp4.py`) instead of screen-recording.
- **Guide images:** these come from the longer guide walkthrough, not the 10 store shots. Only redo them if a
  guide screen changed. To replace one by hand, save it as `Captures/ios-iphone-6.9-guide/iOS-guide-<NN>-<name>.png`
  (the same name replaces the shot) and run `make_guide_images.py`. To change the guide text, edit
  `make_guide_page.py` and run it too.
- **Feature graphic:** it contains no screenshots, so only re-run it when its text or figures change.

### Converting your own images to WebP

Everything above writes WebP itself. For any extra PNG or JPEG (a hand-made banner, an ad, a website image), use
`convert_to_webp.py`:

```bash
python3 convert_to_webp.py banner.jpg                  # writes banner.webp beside it
python3 convert_to_webp.py MyImages/ -o webp-out/      # whole folder, recursively, into webp-out/
python3 convert_to_webp.py shot.png -q 92              # quality 1-100 (default 86, same as the guide images)
python3 convert_to_webp.py logo.png --lossless         # exact pixels, for logos and line art
python3 convert_to_webp.py MyImages/ --dry-run         # show what would be written
```

- **Photos and screenshots:** the default quality is fine. Raise `-q` toward 92 for gradients or fine text.
- **Logos, icons and sharp line art:** use `--lossless`.
- **Transparency:** kept for PNG, so framed phones with rounded corners still work.
- **Originals:** it never deletes them. Check the WebP, then delete the source yourself.
- **Don't convert the store-listing images.** The App Store and Google Play want PNG or JPEG. Use WebP only for
  the website, the promo video and the guide.

---

## 5b. Promo video as an MP4 (with music)

`make_promo_video.py` makes the HTML page. `make_promo_mp4.py` turns that page into a real, high-quality MP4,
frame by frame (it is not a screen recording, so a slow Mac cannot drop frames and two runs are identical).
`make_promo_music.py` makes the soundtrack: an original, modern pop-electronic track (118 BPM, four-on-the-floor
kick, claps, stabs, a build and two drops) made in code, so it is royalty-free and there is nothing to credit.

**One-time install**

```bash
# macOS
brew install ffmpeg
pip3 install playwright pillow numpy
# Google Chrome must be installed (the script drives it). If you would rather use Playwright's own browser:
#   python3 -m playwright install chromium     and remove channel="chrome" in make_promo_mp4.py
ffmpeg -version | head -1      # check
```

On Windows, install FFmpeg and add the folder containing `ffmpeg.exe` to `PATH`, then open a new
terminal and check with `ffmpeg -version`. The MP4 script checks for FFmpeg before opening Chrome
or starting the render.

**Every time** (from `Resources/Images/Screenshots`)

```bash
python3 make_promo_video.py          # rebuild the HTML page from the current iPhone captures
python3 make_promo_music.py          # only needed once, or to change the track (--bpm, --seed, --seconds)
python3 make_promo_mp4.py            # both formats, 4K, 60 fps, with music
```

| Option | Effect |
|---|---|
| `--format 16x9` or `9x16` | Render one format only (default: both) |
| `--scale 1 --fps 30` | Quick 1080p draft to check timing and wording |
| `--range 20-26` | Render only seconds 20 to 26 (the music is cut to match) |
| `--audio my-track.mp3` | Use your own music. Use only music you are licensed to publish |
| `--no-audio` | Silent video |
| `--lossless` | Also write a ProRes 4444 master (`.mov`, very large) |
| `--crf 10` | H.264 quality, lower is better. 10 is visually lossless |

Output: `Store/promo/16x9/promo-16x9.mp4` (3840 x 2160) and `Store/promo/9x16/promo-9x16.mp4` (2160 x 3840).
The music is normalised to -16 LUFS, faded in 1.5 s and out 3 s, and encoded as AAC 320 kbps.

**Time.** The page is about 59 s, which is 3,540 frames at 60 fps. Allow about an hour or more per format at 4K.
While it runs it shows one live line per format: a progress bar, percent, frame count, video seconds, frames per second, elapsed time and ETA. Frames are piped straight to ffmpeg, so no image files are written and there is nothing to clean up afterwards; the only output is the MP4 (and the `.mov` with `--lossless`). Always do a draft first: `python3 make_promo_mp4.py --format 16x9 --scale 1 --fps 30 --range 0-10 --out /tmp/draft.mp4`.

**Where to use it.** It is a standard H.264/AAC file for YouTube, the website and ads. Google Play takes a YouTube
link for its promo video, not a file. App Store app previews have their own length and size rules (short clips at
exact device resolutions), so this 59 s video is not an app preview as it stands.

**Music note.** The track is generated, so I could not listen to it while writing it. Play the draft once and, if the
mood is off, change `--bpm` (try 110 to 124) or `--seed` and regenerate. Keep an eye on the loudness against any
voice-over you add later.

---

## 5c. Capturing the screenshots automatically, one device at a time

Use `capture-store.sh` (in `src/Tests/LoanCalculator.UITests`). It lists every iOS simulator and Android emulator,
you pick one, several (`5,7,13`) or `all`, and it runs them strictly one after another into the right `Captures/`
folders. iPhone goes to `ios-iphone-6.9`, iPad to `ios-ipad-13`, Android phone to `android-phone`, and an emulator
with "tablet" in its name to `android-tablet-10`.

```bash
cd src/Tests/LoanCalculator.UITests
./capture-store.sh                                   # pick from the list
./capture-store.sh --device "iPhone 18 Pro Max" --device "iPad Pro 13-inch (M5)" --avd Medium_Phone_API_36.1
```

After each device it prints `captured N, missed M`. Read `store-report.txt` in that folder for anything it could
not reach. A full run is about 25 minutes per iOS device and 20 for Android, so expect an hour or more for three.

**Before you run it**

- Delete the old `Captures/<device>` folder if you want a clean set.
- Set the app currency to **$** on the device first. It is kept on the device, and an earlier run was captured
  in pounds by mistake. Open one capture afterwards and check the figures.
- Do not drive the same simulator or emulator by hand while it runs.
- First time only: `cd src/Tests/LoanCalculator.UITests && npm install && npm run drivers`.

---

## 5d. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| Android: `Could not find the 'Budget' / 'What If' / 'Loan' tab in the Shell tab bar`, and only `01` to `08` captured | An Android "Loan Affordability Calculator isn't responding" (ANR) dialog is covering the tabs. It starts right after the What If Insights tab opens. Close the dialog, cold-boot the emulator (Device Manager, Cold Boot Now) and re-run. Check the failure screenshot in the folder. The Insights tab itself still needs a fix |
| iPad: `seed saved loans`, `default-24-compare` or `default-22-settings` missed | Saved loans and Compare could not be set up, so `default-23-my-loans` may not show both loans. Re-run the iPad only: `./capture-store.sh --device "iPad Pro 13-inch (M5)"` |
| No Android tablet capture | There is no tablet AVD. Create one in Android Studio (Device Manager, Pixel Tablet, the `android-36.1` image) and name it with "tablet" in it. `avdmanager` from a script may be killed (exit 137) and Java 27 breaks it. Or skip it: `make_store_images.py tablet10` builds the Android tablet images from the iPad captures |
| Typing does nothing on the iOS simulator | Press Shift+Cmd+K (Connect Hardware Keyboard) |
| Captures show the wrong currency | Change it in Settings on the device, delete the folder and re-run |
| `ffmpeg was not found on PATH` | Install FFmpeg (`brew install ffmpeg` on macOS), add its executable folder to `PATH` on Windows, then open a new terminal and check with `ffmpeg -version` |
| `Looks like Playwright was just installed or updated` | The browser Playwright wants is not downloaded. The MP4 script uses Google Chrome instead, so install Chrome. Otherwise `python3 -m playwright install chromium` |
| `ModuleNotFoundError: playwright` or `numpy` | `pip3 install playwright pillow numpy` |
| `BrokenPipeError` when rendering | ffmpeg stopped. Usually the output folder does not exist (`--out` path) or ffmpeg printed an error above it. Create the folder and re-run |
| `audio file not found` | Run `python3 make_promo_music.py`, or pass `--no-audio` or `--audio <file>` |
| Video shows old screens or figures | The page was not rebuilt after recapturing. Run `python3 make_promo_video.py`, then `make_promo_mp4.py` |
| A scene is missing from the video | Its capture is missing. `python3 make_promo_video.py --list` shows what each scene needs |
| A frame looks wrong at one moment | Re-render just that part with `--range` and `--scale 1`, then compare |

---

## 6. Checklist before uploading

- [ ] No keyboard, popup or half-typed field in any shot.
- [ ] Every outcome figure is a real number, not `-` or `0`.
- [ ] No test rows (`SeedIncome…`, `SeedExpense…`) visible in Budget.
- [ ] The Compare shot has two differently coloured plans, with one clearly cheaper.
- [ ] Dark theme and Lato font on every shot, so the set looks consistent.
- [ ] iPhone shots are 1320 x 2868 and iPad shots are 2064 x 2752 (`sips -g pixelWidth -g pixelHeight`).
- [ ] `make_store_images.py` reported no missing files for the devices you are shipping.
- [ ] Figures show the **$** currency symbol (check one capture per device).
- [ ] Promo MP4: watched start to end once, music level and mood are right, and there is no wrong or old figure on screen.

---

## 7. Optional extras (the store script does not use them)

The automated run also produced these. Skip them unless you want them for the website or ads.

| Name | Where |
|---|---|
| `default-03-budget-income`, `-04-budget-expenses` | Budget tab ▸ Income / Expenses |
| `default-08-whatif-insights` | What If tab ▸ Insights |
| `default-09-budget-asset-costs` | Budget tab ▸ Asset costs |
| `default-12` to `-19-scenario-…` | The other scenario pages |
| `default-20-loan-details`, `-21-add-income`, `-22-settings` | Loan details page, add-income form, Settings |
| `forest-…`, `light-…`, `warm-…` | Same hero screens in other themes (Settings ▸ Theme) |
| `landscape-01` to `-04` | Rotated to landscape |
