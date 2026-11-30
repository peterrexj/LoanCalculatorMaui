# Third Improvement — competitor-informed presentation, saved loans, store assets, HTML promo video

Source: 7 competitor store screenshots + 1 landscape feature graphic reviewed from `~/Downloads`
(`sample01`–`sample07`, `landscapeview_store`). Nothing here is built yet.

---

## 1. What the competitors do that we don't

| Pattern seen | Where | Our state | Verdict |
|---|---|---|---|
| **One-line principal/interest split bar** with `46% Principal / 54% Interest` under the hero payment | sample01, 03, landscape | We show 3 summary tiles on Asset tab; the split lives only in the Amortisation stacked-bar chart and Insights | **Add** — biggest presentational win, cheap |
| **Hero card**: one huge monthly figure, supporting "Total repaid / Interest" pair underneath | sample01, 04, landscape | Figures are in small gradient tiles of equal weight | **Add** — make monthly payment the single dominant number |
| **Progress ring / "33% paid" + "Debt-free by 2049"** in a header card | sample05, 06 | Not present | **Add** to Amortisation header |
| **Amortisation as yearly rows**, each with its own mini principal/interest bar and closing balance | sample05 | We have a plain 4-column paged table | **Add** — yearly cards with mini split bars; keep the table behind a "Monthly" toggle |
| **Balance-projection line** (declining area chart) | sample06 | We have a stacked bar + balance line in one chart (dense) | **Simplify** — add a clean standalone balance area chart, keep the combined one as detail |
| **Interest saved / Time saved** tiles | sample06 | Extra Repayment scenario shows this, but buried in What If | **Surface** on the Loan page when an extra repayment is set |
| **Saved loans list** (name, amount · rate · term, payment, "Paid off Nov 2036") | sample07 | Not present | **Add** (see §2) |
| **Compare plans A/B**, "Difference in total repaid", lowest-total callout | sample03 | Planned in `plan/SecondImprovement/14` but never built | **Reframe** (see §2) |
| Loan-type chips (Home/Car/Education/Personal) | sample01, 04 | Not present | **Skip for now** — only meaningful if saved loans exist; becomes a label/icon on a saved loan |
| Savings-growth calculator | sample02 | Different product | **Skip** — out of scope |

**Recommended order of presentation work (smallest first):**
1. `PrincipalInterestSplitBar` — reusable control (two-segment rounded bar + two labels). Used on Asset hero, Amortisation header, Compare, Saved-loan rows. Pure `GraphicsView`/`Grid` with two `*`-width columns; **not Syncfusion**, so none of the iOS overlay problems in CLAUDE.md.
2. Asset-tab hero card: payment dominant, split bar beneath, total repaid / interest pair.
3. Amortisation header: paid-off %, debt-free date, "you've paid $X of $Y" progress bar — read-only, derived from the existing schedule.
4. Yearly rows with mini bars (`BindableLayout` or `SfListView` — prefer `BindableLayout` in a `ScrollView`; 30 rows is cheap and avoids the autofit/scroll trap documented in CLAUDE.md).

All new XAML: `{DynamicResource DefaultFontFamily}`, `LoanApp*` keys only; add any new keys to **all four** theme files and run `ThemeFiles_ShouldHave_EqualKeys`. Add `AutomationId`s (`LoanSplitBar`, `AmortHeaderPaidPercent`, …) and assert on the figure, not just existence.

---

## 2. Compare vs. Save/Load — recommendation: **Save/Load first, Compare second, built on it**

You asked which. They are not alternatives: compare needs two loans stored somewhere, so saved loans are the foundation.

**Phase A — Saved loans (do this).**
- `SavedLoan` = the *inputs only* (name, asset, deposit, rate, term, frequency, optional type) — this is what `plan/SecondImprovement/14` already specced as `LoanScenario`. No income/expense.
- Persist as one file, `savedloans.json`, **single writer through a `SemaphoreSlim`** — the `namevaluedata.json` corruption in CLAUDE.md is exactly this failure mode.
- UI: "Save loan" / "My loans" on the Loan page header → list screen (modal page, same four-dismissal-route shape as `LoanDetailsPage`). Row = name, `asset · rate · term`, payment/month, "Paid off <month year>", plus the split bar. Tap = load into `LoanViewModel`; swipe/long-press = rename/delete.
- Loading must go through the model's commit order (asset → exactly one side of the deposit/loan split last) — reuse `WizardViewModel.Commit()` logic, don't assign three setters independently.
- Free tier: 1–2 saved loans; premium: unlimited. (Respect `TESTING_PREMIUM_OVERRIDE` release blocker.)

**Phase B — Compare (small once A exists).**
- "Compare" button on the saved-loans list: pick any two → side-by-side Plan A / Plan B card with rate, term, payment, total repaid, interest, split bar each, and a headline "Plan B costs $51,135 less overall" (sample03).
- Compute from two `HomeLoanInformation` instances created off-screen — **do not** reuse the live singleton `LoanViewModel` for the second loan.
- Also allow "Compare with current inputs" so no saving is needed for a quick look.

**Phase C (optional)** — the existing What If rate/term/extra-repayment scenarios could link to "Save as Plan B".

Tests: unit tests in `LoanCalculator.UnitTests` for save/load round-trip, corrupt-file self-heal, and the commit-order invariant (loading a loan whose cost > deposit must not credit the deposit — see "Cost increases grow the loan").

---

## 3. Missing features worth considering (ranked)

1. Saved loans + compare (above).
2. Interest-saved / time-saved shown on the Loan page when an extra repayment is entered.
3. Share / export summary — already specced in `plan/SecondImprovement/16`; the video should show Export, so this should exist and look good first. (PDF generation exists in Core.)
4. Debt-free date + paid-%: pure derivation, comes free with §1.3.
5. Loan-type label (home / car / personal / student) — cosmetic, only with saved loans.

Not recommended: savings calculator, currency/loan-type tabs on the main calculator (dilutes "affordability" positioning).

---

## 4. Store images — tablet set + landscape feature graphic

**Existing pipeline:** `Resources/Images/Screenshots/make_store_images.py` + `store_styles.py` (20 styles). It already has `ipad` (2064×2752) and `android` (1080×2160) device configs, and `Captures/ios-ipad-13/` has 76 raw files. So the iPad set is mostly *run it with a different look*, not new infrastructure.

What is genuinely missing:
- **Android 7"/10" tablet**: Play requires separate tablet screenshots. Reuse the iPad captures, but the tablet images must be *different from the phone set*: tablet-specific style choices (landscape-capable framing, two-device compositions), different hero order emphasising the wide layouts (Amortisation table, What If), different headlines. Add a `tablet` entry to `DEVICES` (e.g. 1600×2560 portrait **and** 2560×1600 landscape) rather than reusing `ipad`.
- **Landscape variants**: add a `landscape=True` layout path to `store_styles.py` — headline left (~45%), device right, vertical stack of 1–2 stats — like the reference.
- **Feature graphic 1024×500** (Play): sample "landscapeview_store" is the model — dark teal gradient, kicker line ("Home · Car · Student loans"), gold rule, big white + mint two-line headline, one-line sub, a pill chip, and on the right a **hand-built "card" mock** of the hero figure with split bar. Build it as a new script `make_feature_graphic.py` using Pillow, drawing the card from real numbers (don't screenshot-crop; it stays sharp at any size). Our palette (NAVY/TEAL/GLOW) already matches.
- Capture gaps: new screens from §1 (split bar hero, amortisation header, saved loans, compare) need new captures in the `StoreScreenshots` UI-test fixture before they can appear anywhere. **So do §1/§2 before final store images.**

Store output is git-ignored; scripts and captures are the source of truth.

---

## 5. HTML "video" generated by Python

**Approach:** `Resources/Images/Screenshots/make_promo_video.py` writes a single self-contained `promo/index.html` (+ asset folder). No MP4. Playback is CSS/JS timeline.

**Design**
- A `SCENES` list at the top of the Python file is the only thing you edit: each scene = `{duration, headline, subline, bullets[], screens[] (capture stems), layout (text-left|text-right|dual-phone|full-bleed), bg (palette key)}`. Re-run the script → new HTML.
- Runtime is a tiny vanilla-JS scheduler: scenes are `<section>`s; a master clock (`requestAnimationFrame`) adds/removes `.active` and sets a CSS variable for progress. Transitions and phone slides are CSS transforms/opacity only (GPU-composited, smooth at 4K).
- Layout is authored on a fixed **3840×2160 stage** and scaled with `transform: scale()` to the window, so it is resolution independent and looks identical from laptop to 4K TV. Portrait stage option via a `--format 9x16` flag for social.
- Phones: reuse `framed_device()` from `make_store_images.py` to produce framed PNG/WebP once into `promo/assets/` (import it — don't duplicate the frame code). Backgrounds: animated CSS gradients + blurred glow blobs using the existing palette family.
- Controls: space = play/pause, ←/→ = scene, `?autoplay`, `?loop`, `?scene=3`, and a hidden `?record` mode that hides the cursor/controls so it can be screen-recorded to a real MP4 later if ever needed (Chrome + QuickTime/OBS) — the only route to a file, and optional.
- Content = **features, not a guide** (per your direction): Affordability answer → loan setup → principal/interest split → amortisation with paid-% → budget summary → nine What If scenarios → stress test → projection → saved loans & compare → **PDF/Share export** → themes & fonts → privacy ("all data stays on your device"). ~60–90 s, scenes 5–8 s each.
- Typewriter/count-up on figures (CSS `@property` + JS), staggered bullet reveal on the side, phone parallax between scenes.

**Dependency:** screens for saved loans/compare/export must be captured first (§1, §2, §3.3). Scenes using existing screens can ship earlier; the script should skip a scene whose capture is missing (warn, don't fail).

---

## 6. Suggested sequence

1. §1 presentation (split bar → hero → amortisation header/rows). ~1 session.
2. §2 Phase A saved loans + unit tests. ~1–2 sessions.
3. §2 Phase B compare. ~1 session.
4. Extend UI-test `StoreScreenshots` fixture with new screens; capture phone, iPad, Android tablet.
5. §4 tablet + landscape styles, feature graphic.
6. §5 HTML video script.

Items 5–6 are independent of 1–3 only for the screens that already exist; the best marketing assets need the new features, so they go last.

## Decisions (confirmed 2026-11-25)

- Free tier: **2 saved loans**; premium unlimited.
- Android tablet images: **10" only**.
- Video: **both 16:9 and 9:16** (`--format 16x9|9x16`, one HTML per format).
