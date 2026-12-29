using LoanCalculator.Core.Helper;
using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.Enums;
using LoanCalculator.Core.Models.Income.Summary;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculatorMaui.Services;
using Pj.Library;
using System.Globalization;

namespace LoanCalculator.Core.Services
{
    public static class SharedServiceCore
    {
        private static ILocalStorage? _localStorage;
        public static ILocalStorage LocalStorage => _localStorage ??= ServiceLocator.GetService<ILocalStorage>();

        // Test-only injection points — not for production use.
        internal static void SetLocalStorage(ILocalStorage storage) => _localStorage = storage;
        internal static void ResetLocalStorage() => _localStorage = null;

        private static IErrorHandlingService? _errorHandlingService;
        public static IErrorHandlingService ErrorHandlingService => _errorHandlingService ??= ServiceLocator.GetService<IErrorHandlingService>();

        // Test-only. The resolved service is cached for the life of the process, so a fixture that
        // injects one would otherwise keep serving it to every fixture that runs afterwards.
        internal static void ResetErrorHandlingService() => _errorHandlingService = null;

        private static IAlertService? _alertService;
        public static IAlertService AlertService => _alertService ??= ServiceLocator.GetService<IAlertService>();

        private static INameValueDataService? _nameValueDataService;
        public static INameValueDataService? NameValueDataService => _nameValueDataService ??= ServiceLocator.GetService<INameValueDataService>();

        private static IAppInformation? _appInformation;
        public static IAppInformation? AppInformation => _appInformation ??= ServiceLocator.GetService<IAppInformation>();

        private static bool _loadSafe = false;
        public static bool LoadSafe => _loadSafe;
        public static void LoadSafeOn() => _loadSafe = true;
        public static void LoadSafeOff() => _loadSafe = false;

        // Dirty flags — set when a tab saves new data so other tabs know to refresh
        // their cross-tab summaries on next appearance instead of skipping the load.
        public static bool IsIncomeDirty { get; private set; }
        public static bool IsExpenseDirty { get; private set; }
        public static bool IsLoanDirty { get; private set; }
        public static bool IsCurrencyDirty { get; private set; }

        public static void MarkIncomeDirty() => IsIncomeDirty = true;
        public static void MarkExpenseDirty() => IsExpenseDirty = true;
        public static void MarkLoanDirty() => IsLoanDirty = true;
        public static void MarkCurrencyDirty() => IsCurrencyDirty = true;

        public static void ClearIncomeDirty() => IsIncomeDirty = false;
        public static void ClearExpenseDirty() => IsExpenseDirty = false;
        public static void ClearLoanDirty() => IsLoanDirty = false;
        public static void ClearCurrencyDirty() => IsCurrencyDirty = false;

        public static async Task<T?> LoadDataFile<T>()
        {
            T? data = default;

            try
            {
                LocalStorage.Initialize();
                data = await LocalStorage.GetData<T>().ConfigureAwait(false);
            }
            catch (Exception e)
            {
                ErrorHandlingService.HandleException(e);
            }

            return data;
        }

        /// <summary>
        /// The most recent save kicked off by <see cref="SaveData{T}"/>.
        /// </summary>
        /// <remarks>
        /// Exists so tests can await the write instead of racing it. <see cref="SaveData{T}"/> is
        /// deliberately fire-and-forget, so a test that calls it and immediately asserts against a
        /// mocked <see cref="ILocalStorage"/> is asserting before the background task has reached
        /// the mock — it passes or fails on thread-pool timing. Production code must NOT await
        /// this; the whole point of SaveData is that callers never block on disk.
        /// </remarks>
        public static Task LastSaveCompleted { get; private set; } = Task.CompletedTask;

        public static void SaveData<T>(T data)
        {
            if (_loadSafe) return;

            LastSaveCompleted = Task.Run(async () =>
            {
                try
                {
                    await LocalStorage.SaveData(data).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    ErrorHandlingService.HandleException(e);
                }
            });
        }

        #region Inter Model Data Transfer

        public static async Task<ExpenseViewModel> GetExpenseSummaryAsync()
        {
            var temp = await LocalStorage.GetData<ExpenseViewModel>().ConfigureAwait(false);
            if (temp == null) return new ExpenseViewModel();
            temp.TransactionRecords?.SumUpData();
            return temp;
        }

        public static async Task<IncomeViewModel> GetIncomeSummaryAsync()
        {
            var temp = await LocalStorage.GetData<IncomeViewModel>().ConfigureAwait(false);
            if (temp == null) return new IncomeViewModel();
            temp.TransactionRecords?.SumUpData();
            return temp;
        }

        public static async Task<(IncomeExpenseSummary?, PaymentOutput?)> GetLoanViewModelAsync()
        {
            var temp = await LocalStorage.GetData<LoanViewModel>().ConfigureAwait(false);
            if (temp == null) return (new IncomeExpenseSummary(), new PaymentOutput());
            temp.TransactionRecords?.SumUpData();
            return (temp.TransactionRecords?.IncomeExpenseSummary, temp.HomeLoanInfo?.PaymentSummary?.Payment);
        }

        #endregion

        #region Disclaimer Data

        public static bool ShouldShowAppLaunchDisclaimer()
        {
            return NameValueDataService != null && NameValueDataService.NameValueDataModel.HasShowAppLaunchDisclaimer != true;
        }

        public static void SetAppLaunchDisclaimerShown()
        {
            if (NameValueDataService != null)
            {
                NameValueDataService.NameValueDataModel.HasShowAppLaunchDisclaimer = true;
                NameValueDataService.SaveNameValueData();
            }
            DisclaimerAccepted?.Invoke(null, EventArgs.Empty);
        }

        // Fired when the user accepts the disclaimer — used to auto-show the wizard on first launch.
        public static event EventHandler? DisclaimerAccepted;

        public static bool ShouldShowWizard()
        {
            return NameValueDataService != null && NameValueDataService.NameValueDataModel.HasShownWizard != true;
        }

        public static void SetWizardShown()
        {
            if (NameValueDataService != null)
            {
                NameValueDataService.NameValueDataModel.HasShownWizard = true;
                NameValueDataService.SaveNameValueData();
            }
        }

        /// <summary>
        /// Set when the user deletes their loan data, so the Loan tab opens the setup wizard the
        /// next time it appears. One-shot: <see cref="ConsumeLoanSetupPrompt"/> clears it.
        /// </summary>
        /// <remarks>
        /// Session state, not persisted. The first-run wizard is driven by <c>HasShownWizard</c> in
        /// <c>namevaluedata.json</c> and that flag must stay set — reusing it here would make the
        /// wizard reappear on every launch after a delete, and would mean writing to the file that
        /// CLAUDE.md records as having corrupted itself under concurrent writes.
        ///
        /// A flag rather than Settings pushing the wizard itself: the user is on the Settings tab
        /// when they delete, and the wizard is a modal owned by LoanView. Arming a flag keeps the
        /// navigation with the page that owns it.
        /// </remarks>
        private static bool _loanSetupPromptPending;

        public static void RequestLoanSetupPrompt() => _loanSetupPromptPending = true;

        /// <summary>Returns true at most once per request, so the wizard opens a single time.</summary>
        public static bool ConsumeLoanSetupPrompt()
        {
            if (!_loanSetupPromptPending) return false;

            _loanSetupPromptPending = false;
            return true;
        }

        public static string DisclaimerData
        {
            get
            {
                var disclaimerData = PjUtility.Runtime.GetAssembly("LoanCalculatorMaui")
                    .GetEmbeddedResourceAsText(
                        "LoanCalculatorMaui.Extensions.DisclaimerData.AppLaunchDisclaimerData.html")
                    .Replace("{{AppName}}", AppInformation?.ApplicationTitle ?? "Loan Affordability Calculator");

                return ReplaceColorsWithResourceKeys(disclaimerData);
            }
        }

        public static string PrivacyPolicyData
        {
            get
            {
                var privacyPolicyData = PjUtility.Runtime.GetAssembly("LoanCalculatorMaui")
                    .GetEmbeddedResourceAsText(
                        "LoanCalculatorMaui.Extensions.DisclaimerData.PrivacyPolicyData.html")
                    .Replace("{{AppName}}", AppInformation?.ApplicationTitle ?? "Loan Affordability Calculator");

                return ReplaceColorsWithResourceKeys(privacyPolicyData);
            }
        }
        private static string ReplaceColorsWithResourceKeys(string content)
        {
            try
            {
                var colorMappings = new Dictionary<string, string>
                {
                    { "#758d84", "LoanAppDisclaimerBodyBackgroundColor" },
                    { "#091818", "LoanAppDisclaimerHeaderBackgroundColor" },
                    { "#b9c4c4", "LoanAppDisclaimerHeaderTextColor" },
                    { "#0E8388", "LoanAppDisclaimerHeaderBorderColor" },
                    { "#dee7e4", "LoanAppDisclaimerContentBackgroundColor" },
                    { "#2c3531", "LoanAppDisclaimerContentBoxShadowColor" },
                    { "#091817", "LoanAppDisclaimerHeader2TextColor" },
                    { "#7355dc", "LoanAppDisclaimerContentForegroundColor" }
                };

                foreach (var mapping in colorMappings)
                {
                    if (Application.Current.Resources.TryGetValue(mapping.Value, out var resourceValue) && resourceValue is Color color)
                    {
                        var colorHex = color.ToHex();
                        content = content.Replace(mapping.Key, colorHex);
                    }
                }
            }
            catch (Exception e)
            {
                _errorHandlingService.HandleException(e);
            }

            return content;
        }

        #endregion

        #region Premium

        // ╔══════════════════════════════════════════════════════════════════════╗
        // ║  ⚠️  TESTING ONLY — COMMENT OUT BEFORE RELEASE / APP STORE SUBMIT  ⚠️  ║
        // ║  Set to true to bypass all trial restrictions during local testing.   ║
        // ║  Search for TESTING_PREMIUM_OVERRIDE to find this flag.              ║
        // ╚══════════════════════════════════════════════════════════════════════╝
        private const bool TESTING_PREMIUM_OVERRIDE = false; // ← set true to bypass trial gates during local testing
        // ────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Forces entitlement for unit tests. <c>null</c> means normal resolution.
        /// </summary>
        /// <remarks>
        /// <c>internal</c>, reachable only by <c>LoanCalculator.UnitTests</c> via the
        /// <c>InternalsVisibleTo</c> already on this assembly — deliberately NOT a public switch,
        /// which would be a way to turn premium on from anywhere.
        ///
        /// Needed because the unit tests run with no MAUI host, so <c>SecureStorage</c> throws, the
        /// catch below returns false, and every test is a trial user. That was invisible while
        /// <c>TESTING_PREMIUM_OVERRIDE</c> was true, and it matters to any test asserting on copy
        /// or a figure that entitlement changes — see <c>AffordabilityTextDescription</c>, which
        /// returns " try premium" rather than the real description.
        /// </remarks>
        internal static bool? EntitlementOverrideForTests { get; set; }

        public static bool IsTrialUser => !IsPremiumUser();

        public static bool IsPremiumUser()
        {
            try
            {
                if (EntitlementOverrideForTests is bool forTests) return forTests;

                if (TESTING_PREMIUM_OVERRIDE) return true; // ← comment out for release

                if (AppInformation is { IsFullyPaidApplication: true }) return true;

                var value = SecureStorage.GetAsync("IsPremium").GetAwaiter().GetResult();
                return value == "true";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] IsPremium read failed: {ex.Message}");
                return false;
            }
        }

        /// <remarks>
        /// Honours <c>TESTING_PREMIUM_OVERRIDE</c>, which it did NOT before. The sync overload has
        /// always short-circuited on it, so while the flag was on these two returned opposite
        /// answers — gating through the async path looked like a gate that did not work.
        /// </remarks>
        public static async Task<bool> IsPremiumUserAsync()
        {
            try
            {
                if (EntitlementOverrideForTests is bool forTests) return forTests;

                if (TESTING_PREMIUM_OVERRIDE) return true; // ← comment out for release

                if (AppInformation is { IsFullyPaidApplication: true }) return true;

                var value = await SecureStorage.GetAsync("IsPremium").ConfigureAwait(false);
                return value == "true";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] IsPremium read failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Raised after entitlement changes, so masked figures can be rebuilt without the user
        /// having to leave and re-enter the tab. The write below is fire-and-forget and notified
        /// nobody, which meant a successful purchase left every locked figure locked.
        /// </summary>
        public static event Action? PremiumStateChanged;

        public static void UpdateToPremium()
        {
            try
            {
                _ = Task.Run(() => SecureStorage.SetAsync("IsPremium", "true"));
                PremiumStateChanged?.Invoke();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] IsPremium write failed: {ex.Message}");
            }
        }

#if DEBUG
        /// <summary>
        /// Clears the purchase, DEBUG builds only.
        /// </summary>
        /// <remarks>
        /// Nothing in the app has ever cleared entitlement, so on any device that has purchased —
        /// which includes every dev device after one test — the locked state could not be reached
        /// again without uninstalling. That made the whole of premium effectively untestable, which
        /// is a large part of why the gates were never exercised.
        ///
        /// DEBUG-only and surfaced only in Settings under the same guard, so it cannot ship.
        /// Note it cannot revoke a real store entitlement: a restore will legitimately bring
        /// premium back, which is the correct behaviour and worth knowing when testing.
        /// </remarks>
        public static void DebugResetPremium()
        {
            try
            {
                SecureStorage.Remove("IsPremium");
                PremiumStateChanged?.Invoke();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] IsPremium reset failed: {ex.Message}");
            }
        }
#endif

        #endregion

        #region Trial Current Day

        private const string LastAccessKey = "LastAccessDate";

        public static async Task<bool> IsCurrentDayAsync()
        {
            try
            {
                var storedDateStr = await SecureStorage.GetAsync(LastAccessKey).ConfigureAwait(false);
                var todayStr = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

                if (storedDateStr == todayStr) return true;

                // It's a new day; update the stored value
                await SecureStorage.SetAsync(LastAccessKey, todayStr).ConfigureAwait(false);
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] LastAccessDate failed: {ex.Message}");
                return false;
            }
        }

        private const string DataWipeAlertKey = "DataWipeAlertDate";

        public static async Task<bool> HasAlertedUserForDataWipeAsync()
        {
            try
            {
                var storedDateStr = await SecureStorage.GetAsync(DataWipeAlertKey).ConfigureAwait(false);
                var todayStr = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");

                if (storedDateStr == todayStr) return true;

                // New day or never alerted; update the stored value
                await SecureStorage.SetAsync(DataWipeAlertKey, todayStr).ConfigureAwait(false);
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] DataWipeAlertDate failed: {ex.Message}");
                return false;
            }
        }

        public static async Task<bool> AlertUserForDataWipe()
        {
            try
            {
                return await AlertService.ShowConfirmationAsync("Trial Version Notice",
                    "Your data will be cleared at the end of the session. To keep your data, access all features, and continue using the app beyond today, please upgrade to the premium version.",
                    "See Plan", "Understood");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SecureStorage] DataWipeAlertDate failed: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Currency

        public const string SelectedCurrencyKey = "SelectedCurrencyISO";
        private static List<CurrencyModel?>? _currencies;

        private static readonly string[] TopISO =
        {
            "USD", "EUR", "JPY", "GBP", "AUD", "CAD", "CHF", "CNY", "HKD", "NZD",
            "SEK", "KRW", "SGD", "NOK", "MXN", "INR", "RUB", "ZAR", "TRY", "BRL"
        };

        // .NET resolves a currency symbol per culture, and CultureInfo.GetCultures returns them
        // in an unpredictable order. For some ISO codes the first culture reports the ISO code
        // itself ("USD") or a region-prefixed glyph ("JP¥", "CN¥") instead of the clean symbol.
        // This curated map guarantees the canonical symbol for the common currencies.
        private static readonly Dictionary<string, string> CuratedSymbols = new()
        {
            // Top 20 — guarantee the clean glyph regardless of culture order.
            ["USD"] = "$",   ["EUR"] = "€",   ["JPY"] = "¥",   ["GBP"] = "£",
            ["AUD"] = "$",   ["CAD"] = "CA$", ["CHF"] = "CHF", ["CNY"] = "¥",
            ["HKD"] = "HK$", ["NZD"] = "$",   ["SEK"] = "kr",  ["KRW"] = "₩",
            ["SGD"] = "$",   ["NOK"] = "kr",  ["MXN"] = "$",   ["INR"] = "₹",
            ["RUB"] = "₽",   ["ZAR"] = "R",   ["TRY"] = "₺",   ["BRL"] = "R$",

            // Currencies where .NET has no glyph and falls back to the bare ISO code —
            // supply the established symbol so the dropdown doesn't read e.g. "(RON) RON".
            ["RON"] = "lei", ["RSD"] = "дин.", ["KPW"] = "₩",  ["TMT"] = "m",
            ["ZWG"] = "ZiG",
        };

        // Pick the cleanest symbol .NET offers for an ISO code: prefer one that is NOT the
        // ISO code itself and is the shortest (glyphs like "$", "¥" over "US$", "JP¥").
        private static string BestSymbolForIso(string iso, IEnumerable<string> candidates)
        {
            if (CuratedSymbols.TryGetValue(iso, out var curated)) return curated;

            var usable = candidates
                .Where(s => !string.IsNullOrWhiteSpace(s) && s != iso)
                .OrderBy(s => s.Length)
                .ToList();

            return usable.FirstOrDefault() ?? iso;
        }

        public static List<CurrencyModel?>? Currencies
        {
            get
            {
                if (_currencies == null)
                {
                    // Group all specific cultures by ISO currency so we can choose the best symbol.
                    var byIso = CultureInfo
                        .GetCultures(CultureTypes.SpecificCultures)
                        .Select(culture =>
                        {
                            try
                            {
                                var region = new RegionInfo(culture.Name);
                                return (region.ISOCurrencySymbol, region.CurrencySymbol, region.CurrencyEnglishName);
                            }
                            catch
                            {
                                return default;
                            }
                        })
                        .Where(x => !string.IsNullOrEmpty(x.ISOCurrencySymbol))
                        .GroupBy(x => x.ISOCurrencySymbol)
                        .Select(g => new CurrencyModel(
                            g.First().CurrencyEnglishName,
                            BestSymbolForIso(g.Key, g.Select(x => x.CurrencySymbol)),
                            g.Key))
                        .ToList();

                    var topCurrencies = byIso
                        .Where(c => TopISO.Contains(c.IsoCode))
                        .OrderBy(c => Array.IndexOf(TopISO, c.IsoCode))
                        .ToList();

                    var otherCurrencies = byIso
                        .Where(c => !TopISO.Contains(c.IsoCode))
                        .OrderBy(c => c.Name)
                        .ToList();

                    _currencies = topCurrencies.Concat(otherCurrencies).Cast<CurrencyModel?>().ToList();
                }
                return _currencies;
            }
        }

        public static string GetCurrencySymbol(string? isoCode)
        {
            if (string.IsNullOrEmpty(isoCode) || string.IsNullOrWhiteSpace(isoCode))
            {
                return "$";
            }
            if (CuratedSymbols.TryGetValue(isoCode, out var curated)) return curated;
            var currency = Currencies?.FirstOrDefault(c => c?.IsoCode == isoCode);
            return currency?.Symbol ?? "$";
        }

        // The ISO currency code for the device's current region (e.g. "USD", "GBP", "INR"),
        // used as the first-launch default before the user picks one explicitly. Falls back
        // to AUD if the device region can't be resolved or isn't in our currency list.
        public static string GetDefaultCurrencyIso()
        {
            try
            {
                var iso = RegionInfo.CurrentRegion?.ISOCurrencySymbol;
                if (!string.IsNullOrWhiteSpace(iso) &&
                    Currencies?.Any(c => c?.IsoCode == iso) == true)
                {
                    return iso;
                }
            }
            catch
            {
                // ignore — fall through to default
            }
            return "AUD";
        }

        public static CultureInfo? GetCultureFromIsoCurrency(string isoCode)
        {
            return CultureInfo
                .GetCultures(CultureTypes.SpecificCultures)
                .Select(culture =>
                {
                    try
                    {
                        var region = new RegionInfo(culture.Name);
                        return (region.ISOCurrencySymbol == isoCode) ? culture : null;
                    }
                    catch
                    {
                        return null;
                    }
                })
                .FirstOrDefault(c => c != null);
        }


        #endregion

        #region Font

        private const string AppFontFamilyKey = "AppFontFamily";

        public static Task<string> GetAppFontFamilyAsync()
        {
            try
            {
                var font = Preferences.Get(AppFontFamilyKey, Constants.RegisteredFonts.DefaultFontFamily);
                return Task.FromResult(font);
            }
            catch
            {
                return Task.FromResult(Constants.RegisteredFonts.DefaultFontFamily);
            }
        }

        public static Task SetAppFontFamilyAsync(string fontFamily)
        {
            try { Preferences.Set(AppFontFamilyKey, fontFamily); }
            catch { }
            return Task.CompletedTask;
        }

        private const string AppTextSizeKey = "AppTextSize";

        /// <summary>
        /// The user's chosen Settings ▸ Text size step. Persisted by NAME (see
        /// <see cref="AppTextSize"/>'s own remarks for why), defaulting to
        /// <see cref="AppTextSize.Default"/> — today's sizes, unchanged, for anyone who has never
        /// touched the setting.
        /// </summary>
        public static Task<AppTextSize> GetAppTextSizeAsync()
        {
            try
            {
                var stored = Preferences.Get(AppTextSizeKey, nameof(AppTextSize.Default));
                var size = Enum.TryParse<AppTextSize>(stored, out var parsed) ? parsed : AppTextSize.Default;
                return Task.FromResult(size);
            }
            catch
            {
                return Task.FromResult(AppTextSize.Default);
            }
        }

        public static Task SetAppTextSizeAsync(AppTextSize size)
        {
            try { Preferences.Set(AppTextSizeKey, size.ToString()); }
            catch { }
            return Task.CompletedTask;
        }

        #endregion

        #region Calculator Settings

        /// <summary>
        /// Hard bounds on a loan term, in years. Nothing anywhere may hold a term outside these.
        /// </summary>
        /// <remarks>
        /// The limits used to live only in the +/- click handlers — <c>OnLoanTermIncrease</c>,
        /// <c>OnMaxLoanTermIncrement</c> and friends — which bounds what a user can <i>type up to</i>
        /// and nothing else. Two holes followed from that: the getters below returned whatever was
        /// in Preferences, so a stored value out of range silently widened the allowed range; and a
        /// term restored from <c>homeloandata.json</c> was never checked at all, because
        /// <c>LoanViewModel.CopyPropertiesFrom</c> assigns the model directly to get past the
        /// <c>HasInitialized</c> guards. A 200-year loan in that file loaded and calculated, and the
        /// stepper then only stopped you making it longer.
        ///
        /// Named constants rather than the literals that were scattered here, so the ceiling is
        /// stated once and <c>LoanSanitiser</c> can enforce the same number.
        /// </remarks>
        public const int MinLoanTermYears = 1;
        public const int AbsoluteMaxLoanTermYears = 50;

        /// <summary>Lowest max-term a user may configure: below this the app is not a mortgage tool.</summary>
        public const int MinConfigurableMaxLoanTermYears = 10;

        /// <summary>Hard bounds on an interest rate, matching the clamp already in the setter.</summary>
        public const double MinInterestRate = 0.01;
        public const double MaxInterestRate = 30.0;

        // Getters clamp as well as the setters. A preference written by an older build, restored
        // from a device backup, or edited by hand is otherwise trusted verbatim.
        public static int GetMaxLoanTermYears() { try { return Math.Clamp(Preferences.Get("MaxLoanTermYears", 30), MinConfigurableMaxLoanTermYears, AbsoluteMaxLoanTermYears); } catch { return 30; } }
        public static double GetDefaultInterestRate() { try { return Math.Clamp(Preferences.Get("DefaultInterestRate", 5.0), MinInterestRate, MaxInterestRate); } catch { return 5.0; } }
        public static int GetDefaultLoanTermYears() { try { return Math.Clamp(Preferences.Get("DefaultLoanTermYears", 30), MinLoanTermYears, GetMaxLoanTermYears()); } catch { return 30; } }
        public static int GetDefaultProjectionYears() { try { return Preferences.Get("DefaultProjectionYears", 10); } catch { return 10; } }
        public static int GetMaxProjectionYears() { try { return Preferences.Get("MaxProjectionYears", 25); } catch { return 25; } }

        // ── Anonymous crash reports (Sentry) ─────────────────────────────────────────────────────
        // A device in the EU / EEA, the UK or Switzerland starts OFF: crash reporting reads device and
        // network information, which ePrivacy-style rules there treat as needing the user's agreement.
        // Everywhere else it starts ON. Once the user touches the switch, their choice is stored and wins.
        // Read at startup (MauiProgram) to decide whether Sentry is initialised at all, so a change
        // takes full effect the next time the app starts.
        private const string CrashReportsEnabledKey = "CrashReportsEnabled";
        private static readonly HashSet<string> CrashReportsOptInRegions = new(StringComparer.OrdinalIgnoreCase)
        {
            "AT","BE","BG","HR","CY","CZ","DK","EE","FI","FR","DE","GR","HU","IE","IT","LV","LT","LU","MT","NL","PL","PT","RO","SK","SI","ES","SE",
            "IS","LI","NO","GB","CH",
        };

        public static bool HasCrashReportsChoice() { try { return Preferences.ContainsKey(CrashReportsEnabledKey); } catch { return false; } }

        public static bool GetCrashReportsEnabled()
        {
            try
            {
                if (Preferences.ContainsKey(CrashReportsEnabledKey)) return Preferences.Get(CrashReportsEnabledKey, true);
                var region = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName;
                return !CrashReportsOptInRegions.Contains(region);
            }
            catch { return false; } // if in doubt, send nothing
        }

        public static void SetCrashReportsEnabled(bool enabled)
        {
            try { Preferences.Set(CrashReportsEnabledKey, enabled); } catch { /* best effort */ }
        }

        public static double GetWhatIfRateDelta() { try { return Preferences.Get("WhatIfRateDelta", 0.5); } catch { return 0.5; } }
        public static double GetWhatIfExtraRepayment() { try { return Preferences.Get("WhatIfExtraRepayment", 500.0); } catch { return 500.0; } }
        public static double GetWhatIfLumpSum() { try { return Preferences.Get("WhatIfLumpSum", 10000.0); } catch { return 10000.0; } }
        public static double GetWhatIfOffsetBalance() { try { return Preferences.Get("WhatIfOffsetBalance", 20000.0); } catch { return 20000.0; } }

        public static double GetLoanRateStep() { try { return Preferences.Get("LoanRateStep", 0.05); } catch { return 0.05; } }
        public static double GetWhatIfRateStep() { try { return Preferences.Get("WhatIfRateStep", 0.25); } catch { return 0.25; } }
        public static double GetWhatIfMonthlyStep() { try { return Preferences.Get("WhatIfMonthlyStep", 100.0); } catch { return 100.0; } }
        public static double GetWhatIfLumpSumStep() { try { return Preferences.Get("WhatIfLumpSumStep", 5000.0); } catch { return 5000.0; } }
        public static double GetWhatIfOffsetStep() { try { return Preferences.Get("WhatIfOffsetStep", 5000.0); } catch { return 5000.0; } }
        public static double GetGrowthRateStep() { try { return Preferences.Get("GrowthRateStep", 0.5); } catch { return 0.5; } }

        // ── Affordability buffer ────────────────────────────────────────────────────────────────
        // The share of monthly income that must be left after the loan, expenses and running costs
        // for the verdict to reach "Affordable". It is the one dial on the five-band scale: the
        // other cut-offs (Comfortable, Tight, and the repayment-relative set) scale in proportion to
        // it, so 15 reproduces the base table and 30 asks for twice the cushion everywhere.
        // 0 means any positive surplus is the top band. Cached because the verdict is read on every
        // slider tick, and Preferences is a platform call.
        public const double DefaultAffordabilityBufferPercent = 15.0;
        public const double MaxAffordabilityBufferPercent = 40.0;
        private static double? _affordabilityBufferPercent;

        /// <summary>Raised after the buffer changes so open pages can refresh their verdict.</summary>
        public static event Action? AffordabilityBufferChanged;

        public static double GetAffordabilityBufferPercent()
        {
            if (_affordabilityBufferPercent.HasValue) return _affordabilityBufferPercent.Value;
            double v;
            try { v = Preferences.Get("AffordabilityBufferPercent", DefaultAffordabilityBufferPercent); }
            catch { v = DefaultAffordabilityBufferPercent; }
            if (double.IsNaN(v)) v = DefaultAffordabilityBufferPercent;
            return (_affordabilityBufferPercent = Math.Clamp(v, 0, MaxAffordabilityBufferPercent)).Value;
        }

        public static void SetAffordabilityBufferPercent(double v)
        {
            if (double.IsNaN(v)) return;
            v = Math.Clamp(v, 0, MaxAffordabilityBufferPercent);
            if (_affordabilityBufferPercent == v) return;
            _affordabilityBufferPercent = v;
            try { Preferences.Set("AffordabilityBufferPercent", v); } catch { /* no platform store (unit tests) - the cached value still applies */ }
            AffordabilityBufferChanged?.Invoke();
        }

        public static void SetMaxLoanTermYears(int v) => Preferences.Set("MaxLoanTermYears", Math.Clamp(v, MinConfigurableMaxLoanTermYears, AbsoluteMaxLoanTermYears));
        public static void SetDefaultInterestRate(double v) => Preferences.Set("DefaultInterestRate", Math.Clamp(v, MinInterestRate, MaxInterestRate));
        public static void SetDefaultLoanTermYears(int v) => Preferences.Set("DefaultLoanTermYears", Math.Clamp(v, MinLoanTermYears, GetMaxLoanTermYears()));
        public static void SetDefaultProjectionYears(int v) => Preferences.Set("DefaultProjectionYears", Math.Clamp(v, 1, 50));
        public static void SetMaxProjectionYears(int v) => Preferences.Set("MaxProjectionYears", Math.Clamp(v, 5, 50));

        public static void SetWhatIfRateDelta(double v) => Preferences.Set("WhatIfRateDelta", Math.Clamp(v, 0.01, 5.0));
        public static void SetWhatIfExtraRepayment(double v) => Preferences.Set("WhatIfExtraRepayment", Math.Clamp(v, 50.0, 50000.0));
        public static void SetWhatIfLumpSum(double v) => Preferences.Set("WhatIfLumpSum", Math.Clamp(v, 1000.0, 500000.0));
        public static void SetWhatIfOffsetBalance(double v) => Preferences.Set("WhatIfOffsetBalance", Math.Clamp(v, 0.0, 1000000.0));

        public static void SetLoanRateStep(double v) => Preferences.Set("LoanRateStep", Math.Clamp(v, 0.01, 1.0));
        public static void SetWhatIfRateStep(double v) => Preferences.Set("WhatIfRateStep", Math.Clamp(v, 0.01, 1.0));
        public static void SetWhatIfMonthlyStep(double v) => Preferences.Set("WhatIfMonthlyStep", Math.Clamp(v, 10.0, 5000.0));
        public static void SetWhatIfLumpSumStep(double v) => Preferences.Set("WhatIfLumpSumStep", Math.Clamp(v, 100.0, 50000.0));
        public static void SetWhatIfOffsetStep(double v) => Preferences.Set("WhatIfOffsetStep", Math.Clamp(v, 100.0, 50000.0));
        public static void SetGrowthRateStep(double v) => Preferences.Set("GrowthRateStep", Math.Clamp(v, 0.1, 5.0));

        #endregion

        public const AppThemes DefaultAppTheme = AppThemes.Dark;
    }
}
