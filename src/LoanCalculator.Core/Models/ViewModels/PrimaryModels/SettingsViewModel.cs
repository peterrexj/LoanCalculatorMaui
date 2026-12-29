using LoanCalculator.Core.Constants;
using LoanCalculator.Core.Models.Enums;
using LoanCalculator.Core.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Input;
using LoanCalculator.Core.Themes;

namespace LoanCalculator.Core.Models.ViewModels.PrimaryModels
{
    public class SettingsViewModel : ViewModelUiBase
    {
        [JsonIgnore] private readonly IErrorHandlingService _errorHandlingService;
        [JsonIgnore] private readonly IAlertService _alertService;
        [JsonIgnore] private readonly IThemeHandler _themeHandler;


        [JsonIgnore] public ICommand DeleteLoanDataCommand { get; }
        [JsonIgnore] public ICommand DeleteExpenseDataCommand { get; }
        [JsonIgnore] public ICommand DeleteIncomeDataCommand { get; }
        [JsonIgnore] public ICommand DeleteAllDataCommand { get; }
        [JsonIgnore] public ICommand ShowDisclaimerCommand { get; }
        [JsonIgnore] public ICommand ShowPrivacyPolicyCommand { get; }
        [JsonIgnore] public ICommand OnShareAppRequestCommand { get; }
        [JsonIgnore] public ICommand OnRateAppRequestCommand { get; }
        [JsonIgnore] public ICommand PopupCloseCommand { get; }
        [JsonIgnore] public ICommand PrivacyPolicyCloseCommand { get; }
        [JsonIgnore] public ICommand OpenPrivacyPolicyUrlCommand { get; }
        [JsonIgnore] public ICommand OpenUserGuideCommand { get; }
        [JsonIgnore]
        public bool IsAllDataDeleteVisible
        {
            get
            {
#if DEBUG
                return true; // Enable in debug mode for testing
#else
                 return false; // Disable in release mode
#endif
            }
        }

        public SettingsViewModel()
        {

        }

        public SettingsViewModel(IErrorHandlingService errorHandlingService, IAlertService alertService, IThemeHandler themeHandler)
        {
            _errorHandlingService = errorHandlingService;
            _alertService = alertService;
            _themeHandler = themeHandler;

            Themes = new ObservableCollection<string>(EnumHelper<AppThemes>.List);

            InitializeSelectedTheme();

            DeleteLoanDataCommand = new Command(async () => await DeleteLoanData());
            DeleteIncomeDataCommand = new Command(async () => await DeleteIncomeData());
            DeleteExpenseDataCommand = new Command(async () => await DeleteExpenseData());
            DeleteAllDataCommand = new Command(async () => await DeleteAllData());
            ShowDisclaimerCommand = new Command(async () => await ShowDisclaimer());
            PopupCloseCommand = new Command(() => IsPopupRequired = false);
            ShowPrivacyPolicyCommand = new Command(async () => await ShowPrivacyPolicy());
            PrivacyPolicyCloseCommand = new Command(() => IsPrivacyPopupRequired = false);
            OpenPrivacyPolicyUrlCommand = new Command(async () => await OpenPrivacyPolicyUrl());
            OpenUserGuideCommand = new Command(async () => await OpenUserGuide());
            OnShareAppRequestCommand = new Command(OnShareAppRequest);
            OnRateAppRequestCommand = new Command(OnRateAppRequest);
        }

        #region Currencies

        [JsonIgnore]
        public ObservableCollection<CurrencyModel> Currencies { get; } =
            new ObservableCollection<CurrencyModel>(
                (SharedServiceCore.Currencies ?? new List<CurrencyModel?>
                {
                    new CurrencyModel("Australian Dollar", "$", "AUD")
                })
                .Where(c => c != null)!
            );

        private CurrencyModel? _selectedCurrency;
        [JsonIgnore]
        public CurrencyModel? SelectedCurrency
        {
            get => _selectedCurrency;
            set
            {
                if (_selectedCurrency != value)
                {
                    _selectedCurrency = value;
                    OnPropertyChanged(nameof(SelectedCurrency));
                    Preferences.Set(SharedServiceCore.SelectedCurrencyKey, _selectedCurrency?.IsoCode);
                    Helper.CurrencySymbol = SharedServiceCore.GetCurrencySymbol(_selectedCurrency?.IsoCode);
                    SharedServiceCore.MarkCurrencyDirty();
                }
            }
        }

        public void LoadSelectedCurrency()
        {
            SelectedCurrency = Currencies.FirstOrDefault(c => c.IsoCode ==
                Preferences.Get(SharedServiceCore.SelectedCurrencyKey, SharedServiceCore.GetDefaultCurrencyIso()));
            OnPropertyChanged(nameof(SelectedCurrency));
        }

        #endregion

        #region Font Family

        [JsonIgnore]
        public ObservableCollection<string> FontFamilies { get; } =
            new ObservableCollection<string>(
                SharedServiceCore.AppInformation?.GetRegisteredFontFamilies()
                ?? RegisteredFonts.GetFontFamilies()
            );

        [JsonIgnore] private string? _selectedFontFamily;
        [JsonIgnore]
        public string? SelectedFontFamily
        {
            get
            {
                if (_selectedFontFamily == null)
                {
                    SharedServiceCore.GetAppFontFamilyAsync().ContinueWith(task =>
                    {
                        if (task.IsFaulted || task.IsCanceled) return;
                        _selectedFontFamily = task.Result;
                        MainThread.BeginInvokeOnMainThread(() => OnPropertyChanged(nameof(SelectedFontFamily)));
                    });
                }
                return _selectedFontFamily;
            }
            set
            {
                if (value == null || isUpdating || _selectedFontFamily == value) return;
                _selectedFontFamily = value;
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    IsPageBusy = true;
                    IsUpdating = true;
                    await Task.Delay(300);
                    await ChangeFontFamilyAsync(_selectedFontFamily);
                });
            }
        }

        private async Task ChangeFontFamilyAsync(string fontFamily)
        {
            try
            {
                await SharedServiceCore.SetAppFontFamilyAsync(fontFamily);
                await ApplyFontFamilyAsync(fontFamily);
                OnPropertyChanged(nameof(SelectedFontFamily));
            }
            catch (Exception ex) { _errorHandlingService.HandleException(ex); }
            finally { IsUpdating = false; IsPageBusy = false; }
        }

        private async Task ApplyFontFamilyAsync(string fontFamily)
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (Application.Current?.Resources != null)
                    Application.Current.Resources["DefaultFontFamily"] = fontFamily;
            });
        }

        /// <summary>
        /// Translates <see cref="AppTextSize"/> to/from the plain display strings
        /// <see cref="SelectedTextSize"/> exposes ("Extra Large", not "ExtraLarge") and that the
        /// four tap chips on Settings compare against via DataTrigger.
        /// </summary>
        /// <remarks>
        /// The Settings UI used to be a combo box bound to an <c>ObservableCollection&lt;string&gt;</c>
        /// here (matching <c>Themes</c> above), but SfComboBoxStyle's shared search/highlight
        /// behaviour matched "Large" as a substring of "Extra Large" and painted part of that row
        /// in the selected colour — see the chip markup's own comment in SettingsView.xaml for the
        /// full story. Moving to tap chips removed that collection; <see cref="SelectedTextSize"/>
        /// itself, and these two translation methods, are unchanged by that.
        /// </remarks>
        private static string ToDisplay(AppTextSize size) => size switch
        {
            AppTextSize.Small => "Small",
            AppTextSize.Default => "Default",
            AppTextSize.Large => "Large",
            AppTextSize.ExtraLarge => "Extra Large",
            _ => size.ToString(),
        };

        private static AppTextSize FromDisplay(string? display) => display switch
        {
            "Small" => AppTextSize.Small,
            "Large" => AppTextSize.Large,
            "Extra Large" => AppTextSize.ExtraLarge,
            _ => AppTextSize.Default,
        };

        [JsonIgnore] private string? _selectedTextSize;
        [JsonIgnore]
        public string? SelectedTextSize
        {
            get
            {
                if (_selectedTextSize == null)
                {
                    SharedServiceCore.GetAppTextSizeAsync().ContinueWith(task =>
                    {
                        if (task.IsFaulted || task.IsCanceled) return;
                        _selectedTextSize = ToDisplay(task.Result);
                        MainThread.BeginInvokeOnMainThread(() => OnPropertyChanged(nameof(SelectedTextSize)));
                    });
                    return ToDisplay(AppTextSize.Default);
                }
                return _selectedTextSize;
            }
            set
            {
                if (value == null || isUpdating || _selectedTextSize == value) return;
                _selectedTextSize = value;
                var size = FromDisplay(value);
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    IsUpdating = true;

                    // Blocks the page while FontScaleHandler.ApplyTextSize runs: that call writes
                    // all 21 scalable font-size keys onto Application.Current.Resources, and every
                    // DynamicResource consumer across the WHOLE app re-measures in response — not
                    // just this page, every page already constructed this session. That is
                    // noticeably slow once several tabs have been visited, and with nothing shown
                    // meanwhile a tap on another chip mid-apply could race the first one.
                    IsPageBusy = true;

                    // A pause before the heavy call, not after setting IsPageBusy and going
                    // straight into it: setting a bound IsVisible only QUEUES a render, so without
                    // this the UI thread could run straight into ApplyTextSize before the overlay
                    // has actually been composited and presented — the exact lesson
                    // BusyOverlayView.RunWithScrimAsync already applied on What If's scrims.
                    //
                    // 50ms, not 1ms. 1ms is shorter than a single frame interval (≈16ms at 60fps),
                    // and Task.Delay carries no guarantee of lining up with the display's own
                    // render/composite cycle — so a 1ms pause could resume before the platform has
                    // actually painted the overlay at all, which would explain the flicker still
                    // being reported after ApplyTextSize itself was changed to yield internally:
                    // yielding mid-loop cannot show a spinner that was never shown in the first
                    // place. 50ms safely clears a frame or two regardless of device refresh rate,
                    // matching the established pattern elsewhere in this app (Budget's OnAppearing
                    // uses 100ms for the same reason; font family's own busy state uses 300ms).
                    await Task.Delay(50);

                    try
                    {
                        await SharedServiceCore.SetAppTextSizeAsync(size);
                        await FontScaleHandler.ApplyTextSize(size);
                        OnPropertyChanged(nameof(SelectedTextSize));
                        OnPropertyChanged(nameof(PopupHeaderHeight));

                        // Symmetric with the pause before ApplyTextSize. ApplyTextSize's own loop
                        // yields after each of the 21 writes, but a yield only guarantees the
                        // message loop gets a turn — not that every cascading re-layout triggered
                        // by the LAST write has actually finished painting by the time the loop
                        // returns. Hiding the overlay immediately after could reveal the page
                        // mid-reflow, which is the same "blank screen" symptom this whole busy
                        // state exists to hide, just at the other end of the operation instead of
                        // the start.
                        await Task.Delay(50);
                    }
                    catch (Exception ex) { _errorHandlingService.HandleException(ex); }
                    finally { IsUpdating = false; IsPageBusy = false; }
                });
            }
        }

        /// <summary>
        /// Height for the Disclaimer / Privacy Policy popup header rows, scaled by the current
        /// text-size choice.
        /// </summary>
        /// <remarks>
        /// SfPopup.HeaderHeight is a plain double that defaults to 50, and it is a HARD height —
        /// the HeaderTemplate is laid out into exactly that many points and clipped to it. Neither
        /// popup used to set it, which is what made the header unreadable once the title started
        /// scaling, and the arithmetic is what explains the platform split that looked so odd:
        ///
        ///   iOS      padding 50 top (status bar / notch on a full-screen popup) + 20 bottom = 70
        ///            points of padding alone inside a 50-point box, so the title had nowhere to
        ///            go and rendered as a clipped sliver.
        ///   Android   padding 20 + 20 = 40 inside 50, leaving 10 points for a title that is 23 at
        ///            Extra Large — clipped too, but enough of it survived to look acceptable.
        ///
        /// So it was never an iOS defect, just a tighter squeeze on the platform that needs the
        /// status-bar inset. PopupDisclaimerView.xaml escapes it by a hair with the same default
        /// 50: 8 points of bottom padding instead of 20, and a title that does NOT scale.
        ///
        /// Computed rather than a generous fixed number, because a fixed box plus scaling text is
        /// the whole bug — see the note on the button styles in Theme.CommonStyles.xaml. Padding is
        /// the platform's own, then room for two lines of title so a wrap cannot clip either.
        /// </remarks>
        /// <summary>Header padding on platforms with a status bar / notch to clear (50 top, 20 bottom).</summary>
        internal const double ApplePopupHeaderPadding = 70.0;

        /// <summary>Header padding elsewhere (20 top, 20 bottom).</summary>
        internal const double PopupHeaderPadding = 40.0;

        [JsonIgnore]
        public double PopupHeaderHeight
        {
            get
            {
                var isApple = DeviceInfo.Platform == DevicePlatform.iOS
                           || DeviceInfo.Platform == DevicePlatform.MacCatalyst;

                // The arithmetic itself lives in FontScaleHandler so it can be tested: this view
                // model cannot be constructed without a DI container (its parameterless ctor
                // reaches ServiceLocator for AppInformation), so nothing reachable from a unit
                // test can read this property.
                return FontScaleHandler.ScaledHeaderHeight(isApple ? ApplePopupHeaderPadding : PopupHeaderPadding);
            }
        }

        #endregion


        [JsonIgnore]
        public ObservableCollection<string> Themes { get; }

        private void InitializeSelectedTheme()
        {
            // Called during startup on the main thread — Task.Run avoids sync-context deadlock.
            var currentTheme = Task.Run(() => _themeHandler.GetCurrentThemeAsync()).GetAwaiter().GetResult();
            _selectedTheme = currentTheme != null
                ? Themes.FirstOrDefault(t => t == currentTheme.ToString())
                : Themes.FirstOrDefault(t => t == SharedServiceCore.DefaultAppTheme.ToString());
        }

        [JsonIgnore]
        private string? _selectedTheme;
        [JsonIgnore]
        public string? SelectedTheme
        {
            get
            {
                if (_selectedTheme == null)
                {
                    _themeHandler.GetCurrentThemeAsync().ContinueWith(task =>
                    {
                        _selectedTheme = task.Result != null ?
                            Themes.FirstOrDefault(t => t == task.Result.ToString()) :
                            Themes.FirstOrDefault(t => t == SharedServiceCore.DefaultAppTheme.ToString());
                    });
                }
                return _selectedTheme;
            }
            set
            {
                if (value == null) return;
                if (isUpdating) return;
                if (_selectedTheme == value) return;

                _selectedTheme = value;

                // Await the theme change operation
                MainThread.BeginInvokeOnMainThread(async void () =>
                {
                    IsPageBusy = true;
                    IsUpdating = true;

                    await Task.Delay(500);
                    await ChangeThemeAsync(_selectedTheme);
                });
            }
        }

        private async Task ChangeThemeAsync(string selectedTheme)
        {
            try
            {
                var appTheme = EnumHelper<AppThemes>.FromString(selectedTheme);
                await SaveAndApplyApplicationThemeAsync(appTheme);

                OnPropertyChanged(nameof(SelectedTheme)); // Notify UI of the change
            }
            catch (Exception ex)
            {
                _errorHandlingService.HandleException(ex); // Handle any errors
            }
            finally
            {
                IsUpdating = false;
                IsPageBusy = false;
            }
        }

        private async Task SaveAndApplyApplicationThemeAsync(AppThemes theme)
        {
            SharedServiceCore.SaveData(new ThemeSelect { Theme = theme });
            await ApplyApplicationThemeAsync(theme);
        }

        private async Task ApplyApplicationThemeAsync(AppThemes theme)
        {
            await MainThread.InvokeOnMainThreadAsync(() => _themeHandler.LoadDefaultStyle(theme));
        }


        private async Task DeleteDataWithConfirmationAsync<T>(string title = "Important", string message = "Do you wish to delete the data?", string accept = "Yes", string cancel = "No")
        {
            var response = await _alertService.ShowConfirmationAsync(title, message, accept, cancel);
            if (!response)
                return;

            await SharedServiceCore.LocalStorage.ClearData<T>();
            DiscardDeletedData(typeof(T));
        }

        /// <summary>
        /// Clearing a JSON file deletes only the persisted copy. The Budget tab holds the records in
        /// memory and is the source every other tab reads, so they have to be emptied too and the
        /// cross-tab caches told to re-read — otherwise deleting income or expenses leaves Budget
        /// still listing them, and the Loan and What If tabs still computing affordability from
        /// them, until the app is restarted.
        /// </summary>
        private static void DiscardDeletedData(Type dataType)
        {
            var budget = TryGetBudgetViewModel();

            if (dataType == typeof(LoanViewModel))
            {
                // Reset the LIVE loan too, not just the file. Clearing only the file left Settings
                // reporting the data deleted while Loan, What If and Budget carried on showing and
                // calculating from it — and a restart then produced different figures again. The
                // asset running costs go back to placeholders with it: they live in the loan file,
                // so leaving them meant Budget's Asset costs tab still listed figures whose file
                // had been deleted.
                TryGetLoanViewModel()?.ResetToDefaults();

                // The loan is now sample data, not the user's, so invite them to re-enter it. The
                // Loan tab picks this up on its next appearance — see SharedServiceCore.
                SharedServiceCore.RequestLoanSetupPrompt();

                SharedServiceCore.MarkLoanDirty();
                return;
            }

            if (dataType == typeof(IncomeViewModel))
            {
                budget?.Income?.TransactionRecords?.DeleteAll();
                budget?.Income?.RefreshIncomePropertyChanged();
                SharedServiceCore.MarkIncomeDirty();
            }
            else if (dataType == typeof(ExpenseViewModel))
            {
                budget?.Expense?.TransactionRecords?.DeleteAll();
                budget?.Expense?.RefreshIncomePropertyChanged();
                SharedServiceCore.MarkExpenseDirty();
            }
        }

        /// <summary>
        /// ServiceLocator dereferences a settable provider, so a null is a better failure here than
        /// taking down the delete action.
        /// </summary>
        private static BudgetViewModel? TryGetBudgetViewModel() => TryGetService<BudgetViewModel>();

        /// <summary>The singleton every tab reads the loan from.</summary>
        private static LoanViewModel? TryGetLoanViewModel() => TryGetService<LoanViewModel>();

        private static T? TryGetService<T>() where T : class
        {
            try
            {
                return ServiceLocator.ServiceProvider == null
                    ? null
                    : ServiceLocator.GetService<T>();
            }
            catch
            {
                return null;
            }
        }
        private async Task DeleteMultipleDataWithConfirmationAsync(IEnumerable<Func<Task>> clearActions, string title = "Important", string message = "Do you wish to delete the data?", string accept = "Yes", string cancel = "No")
        {
            var response = await _alertService.ShowConfirmationAsync(title, message, accept, cancel);
            if (!response)
                return;

            foreach (var action in clearActions)
            {
                await action();
            }

            // The caller's actions are opaque Funcs, so the types cleared are not visible here.
            // DeleteAllData is the only caller and clears loan, income and expense — discard all three.
            DiscardDeletedData(typeof(LoanViewModel));
            DiscardDeletedData(typeof(IncomeViewModel));
            DiscardDeletedData(typeof(ExpenseViewModel));
        }

        private async Task DeleteAllData()
        {
            await DeleteMultipleDataWithConfirmationAsync([
                () => SharedServiceCore.LocalStorage.ClearData<LoanViewModel>(),
                () => SharedServiceCore.LocalStorage.ClearData<IncomeViewModel>(),
                () => SharedServiceCore.LocalStorage.ClearData<ExpenseViewModel>()
            ]);
        }

        private async Task DeleteLoanData() => await DeleteDataWithConfirmationAsync<LoanViewModel>();
        private async Task DeleteIncomeData() => await DeleteDataWithConfirmationAsync<IncomeViewModel>();
        private async Task DeleteExpenseData() => await DeleteDataWithConfirmationAsync<ExpenseViewModel>();

        /// <summary>
        /// Version string for the foot of the Settings page, e.g. "Version 1.12.0 (1)".
        /// </summary>
        /// <remarks>
        /// Read from <see cref="AppInfo"/> rather than hard-coded, so it tracks
        /// ApplicationDisplayVersion/ApplicationVersion in the csproj instead of drifting from the
        /// shipped build. Guarded: AppInfo throws outside a running app host, which would
        /// otherwise take the unit tests down with it.
        /// </remarks>
        [JsonIgnore]
        public string AppVersionDisplay
        {
            get
            {
                try
                {
                    return $"Version {AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})";
                }
                catch
                {
                    return string.Empty;
                }
            }
        }

        public string AppLaunchDisclaimerData => SharedServiceCore.DisclaimerData;

        // Rendered natively (BindableLayout) in the Settings disclaimer popup — see
        // PopupDisclaimerViewModel.ParseHtmlSections for why we avoid a WebView here.
        private ObservableCollection<DisclaimerSection> _disclaimerSections = new();
        [JsonIgnore]
        public ObservableCollection<DisclaimerSection> DisclaimerSections
        {
            get => _disclaimerSections;
            set { _disclaimerSections = value; OnPropertyChanged(nameof(DisclaimerSections)); }
        }

        private bool _isPopupRequired;
        public bool IsPopupRequired
        {
            get => _isPopupRequired;
            set
            {
                _isPopupRequired = value;
                OnPropertyChanged(nameof(IsPopupRequired));
            }
        }
        private async Task ShowDisclaimer()
        {
            DisclaimerSections = PopupDisclaimerViewModel.ParseHtmlSections(SharedServiceCore.DisclaimerData);
            IsPopupRequired = true;
            IsActive = false;

            await Task.Delay(3000);

            IsActive = true;
        }

        public string PrivacyPolicyData => SharedServiceCore.PrivacyPolicyData;

        private ObservableCollection<DisclaimerSection> _privacyPolicySections = new();
        [JsonIgnore]
        public ObservableCollection<DisclaimerSection> PrivacyPolicySections
        {
            get => _privacyPolicySections;
            set { _privacyPolicySections = value; OnPropertyChanged(nameof(PrivacyPolicySections)); }
        }

        private bool _isPrivacyPopupRequired;
        public bool IsPrivacyPopupRequired
        {
            get => _isPrivacyPopupRequired;
            set
            {
                _isPrivacyPopupRequired = value;
                OnPropertyChanged(nameof(IsPrivacyPopupRequired));
            }
        }
        private async Task ShowPrivacyPolicy()
        {
            PrivacyPolicySections = PopupDisclaimerViewModel.ParseHtmlSections(SharedServiceCore.PrivacyPolicyData);
            IsPrivacyPopupRequired = true;
            IsActive = false;

            await Task.Delay(3000);

            IsActive = true;
        }

        // Hosted copy of the privacy policy (also set as the Play/App Store listing URL).
        private const string PrivacyPolicyOnlineUrl =
            "https://www.yoursimpleapps.com/privacy-policy-viewer.html?id=loanaffordcalc";

        private async Task OpenPrivacyPolicyUrl()
        {
            try
            {
                await Launcher.Default.OpenAsync(PrivacyPolicyOnlineUrl);
            }
            catch (Exception e)
            {
                _errorHandlingService.HandleException(e);
            }
        }




        // The step-by-step user guide, hosted on the site rather than bundled so it can be corrected
        // and extended without an app release. Opens in the system browser, like the privacy policy.
        private const string UserGuideUrl =
            "https://www.yoursimpleapps.com/guides/loan-affordability-calculator.html";

        /// <summary>Settings > Anonymous crash reports. Persisted immediately; Sentry is only (re)initialised at launch.</summary>
        [JsonIgnore]
        public bool CrashReportsEnabled
        {
            get => SharedServiceCore.GetCrashReportsEnabled();
            set
            {
                if (value == SharedServiceCore.GetCrashReportsEnabled()) return;
                SharedServiceCore.SetCrashReportsEnabled(value);
                if (!value)
                {
                    // Stop sending right now, not just from the next launch.
                    try { Sentry.SentrySdk.Close(); } catch { /* not initialised */ }
                }
                OnPropertyChanged(nameof(CrashReportsEnabled));
                OnPropertyChanged(nameof(CrashReportsNote));
            }
        }

        [JsonIgnore]
        public string CrashReportsNote => CrashReportsEnabled
            ? "On. Error reports contain no figures or personal details."
            : "Off. Nothing is sent. Turning it on takes effect the next time you open the app.";

        private async Task OpenUserGuide()
        {
            try
            {
                // OpenAsync, not TryOpenAsync: TryOpenAsync asks Android "can anything open this?" first,
                // and on Android 11+ that answers no unless the manifest declares a <queries> entry,
                // so it reported failure on devices that had a perfectly good browser.
                await Launcher.Default.OpenAsync(UserGuideUrl);
            }
            catch (Exception)
            {
                await _alertService.ShowAlertAsync("User guide",
                    "The guide could not be opened. Please check your internet connection and try again.", "OK");
            }
        }

        public void RefreshProperties()
        {
            OnPropertyChanged(nameof(SelectedTheme));
            OnPropertyChanged(nameof(SelectedFontFamily));

            // Not only when the chip is tapped. ThemeHandler restores the saved text size
            // asynchronously at startup, so a page constructed before that finished would have
            // computed its popup header height at an unscaled factor and never revisited it.
            // Re-asking on every appearance costs nothing and closes that window.
            OnPropertyChanged(nameof(PopupHeaderHeight));
            LoadAustralianModeSetting();
            LoadStampDutySetting();
            LoadCalculatorDefaults();
            LoadWhatIfDefaults();
            LoadStepperIncrements();
        }

        #region Australian Mode

        private const string AustralianModeKey = "IsAustralianModeEnabled";

        [JsonIgnore]
        private bool _isAustralianModeEnabled;

        [JsonIgnore]
        public bool IsAustralianModeEnabled
        {
            get => _isAustralianModeEnabled;
            set
            {
                if (_isAustralianModeEnabled == value) return;
                _isAustralianModeEnabled = value;
                Preferences.Set(AustralianModeKey, value);
                OnPropertyChanged(nameof(IsAustralianModeEnabled));

                // When Australian mode changes, stamp duty toggle state and visibility also change
                LoadStampDutySetting();
                OnPropertyChanged(nameof(IsStampDutyToggleEnabled));

                // Push immediately to LoanViewModel so segment reacts without tab switch
                var loanViewModel = ServiceLocator.GetService<LoanViewModel>();
                if (loanViewModel != null)
                    loanViewModel.IsAustralianModeEnabled = value;
            }
        }

        public void LoadAustralianModeSetting()
        {
            // Australian mode is retired from the UI. Its Settings row is hidden, so nothing can
            // switch it on, and a device that had it enabled is reset here rather than left in a
            // state the user can no longer see or change.
            //
            // The feature code and the per-state stamp duty tables are deliberately kept, along
            // with their unit tests: the reason for retiring it is that jurisdiction-specific tax
            // rules need maintaining on every rule change, not that the implementation is wrong.
            // To bring it back, restore the Settings row and delete the reset below.
            if (Preferences.Get(AustralianModeKey, false))
                Preferences.Set(AustralianModeKey, false);

            _isAustralianModeEnabled = false;
            OnPropertyChanged(nameof(IsAustralianModeEnabled));
        }

        #endregion

        #region Stamp Duty Toggle

        private const string StampDutyKey = "IsStampDutyEnabled";

        [JsonIgnore]
        private bool _isStampDutyEnabled;

        [JsonIgnore]
        public bool IsStampDutyEnabled
        {
            get => _isStampDutyEnabled;
            set
            {
                if (_isStampDutyEnabled == value) return;
                _isStampDutyEnabled = value;
                Preferences.Set(StampDutyKey, value);
                OnPropertyChanged(nameof(IsStampDutyEnabled));

                var loanViewModel = ServiceLocator.GetService<LoanViewModel>();
                if (loanViewModel != null)
                {
                    loanViewModel.IsStampDutyEnabled = value;
                    loanViewModel.LoadStampDutySetting();
                }
            }
        }

        // User cannot turn OFF stamp duty when Australian mode is active
        [JsonIgnore]
        public bool IsStampDutyToggleEnabled => !_isAustralianModeEnabled;

        public void LoadStampDutySetting()
        {
            _isStampDutyEnabled = _isAustralianModeEnabled || Preferences.Get(StampDutyKey, false);
            OnPropertyChanged(nameof(IsStampDutyEnabled));
            OnPropertyChanged(nameof(IsStampDutyToggleEnabled));
        }

        #endregion

        #region Calculator Defaults

        [JsonIgnore] private int _maxLoanTermYears;
        [JsonIgnore]
        public int MaxLoanTermYears
        {
            get => _maxLoanTermYears;
            set
            {
                if (_maxLoanTermYears == value) return;
                _maxLoanTermYears = value;
                SharedServiceCore.SetMaxLoanTermYears(value);
                OnPropertyChanged(nameof(MaxLoanTermYears));
                // Revalidate default term — it cannot exceed the new max
                if (_defaultLoanTermYears > value)
                {
                    _defaultLoanTermYears = value;
                    OnPropertyChanged(nameof(DefaultLoanTermYears));
                }
            }
        }

        [JsonIgnore] private int _defaultLoanTermYears;
        [JsonIgnore]
        public int DefaultLoanTermYears
        {
            get => _defaultLoanTermYears;
            set
            {
                if (_defaultLoanTermYears == value) return;
                _defaultLoanTermYears = value;
                SharedServiceCore.SetDefaultLoanTermYears(value);
                OnPropertyChanged(nameof(DefaultLoanTermYears));
            }
        }

        [JsonIgnore] private string _defaultInterestRateText = string.Empty;
        [JsonIgnore]
        public string DefaultInterestRateText
        {
            get => _defaultInterestRateText;
            set
            {
                _defaultInterestRateText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetDefaultInterestRate(d);
                OnPropertyChanged(nameof(DefaultInterestRateText));
            }
        }

        [JsonIgnore] private string _affordabilityBufferText = string.Empty;
        /// <summary>Percent of monthly income that must be left over to read "Affordable" (0-50).</summary>
        [JsonIgnore]
        public string AffordabilityBufferText
        {
            get => _affordabilityBufferText;
            set
            {
                _affordabilityBufferText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetAffordabilityBufferPercent(d);
                OnPropertyChanged(nameof(AffordabilityBufferText));
            }
        }

        [JsonIgnore] private int _defaultProjectionYears;
        [JsonIgnore]
        public int DefaultProjectionYears
        {
            get => _defaultProjectionYears;
            set
            {
                if (_defaultProjectionYears == value) return;
                _defaultProjectionYears = value;
                SharedServiceCore.SetDefaultProjectionYears(value);
                OnPropertyChanged(nameof(DefaultProjectionYears));
            }
        }

        [JsonIgnore] private int _maxProjectionYears;
        [JsonIgnore]
        public int MaxProjectionYears
        {
            get => _maxProjectionYears;
            set
            {
                if (_maxProjectionYears == value) return;
                _maxProjectionYears = value;
                SharedServiceCore.SetMaxProjectionYears(value);
                OnPropertyChanged(nameof(MaxProjectionYears));
                if (_defaultProjectionYears > value)
                {
                    _defaultProjectionYears = value;
                    OnPropertyChanged(nameof(DefaultProjectionYears));
                }
            }
        }

        public void LoadCalculatorDefaults()
        {
            _maxLoanTermYears = SharedServiceCore.GetMaxLoanTermYears();
            _defaultLoanTermYears = SharedServiceCore.GetDefaultLoanTermYears();
            _defaultInterestRateText = SharedServiceCore.GetDefaultInterestRate().ToString("F2");
            _affordabilityBufferText = SharedServiceCore.GetAffordabilityBufferPercent().ToString("0.##");
            OnPropertyChanged(nameof(AffordabilityBufferText));
            _defaultProjectionYears = SharedServiceCore.GetDefaultProjectionYears();
            _maxProjectionYears = SharedServiceCore.GetMaxProjectionYears();
            OnPropertyChanged(nameof(MaxLoanTermYears));
            OnPropertyChanged(nameof(DefaultLoanTermYears));
            OnPropertyChanged(nameof(DefaultInterestRateText));
            OnPropertyChanged(nameof(DefaultProjectionYears));
            OnPropertyChanged(nameof(MaxProjectionYears));
        }

        #endregion

        #region What-If Defaults

        [JsonIgnore] private string _whatIfRateDeltaText = string.Empty;
        [JsonIgnore]
        public string WhatIfRateDeltaText
        {
            get => _whatIfRateDeltaText;
            set
            {
                _whatIfRateDeltaText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfRateDelta(d);
                OnPropertyChanged(nameof(WhatIfRateDeltaText));
            }
        }

        [JsonIgnore] private string _whatIfExtraRepaymentText = string.Empty;
        [JsonIgnore]
        public string WhatIfExtraRepaymentText
        {
            get => _whatIfExtraRepaymentText;
            set
            {
                _whatIfExtraRepaymentText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfExtraRepayment(d);
                OnPropertyChanged(nameof(WhatIfExtraRepaymentText));
            }
        }

        [JsonIgnore] private string _whatIfLumpSumText = string.Empty;
        [JsonIgnore]
        public string WhatIfLumpSumText
        {
            get => _whatIfLumpSumText;
            set
            {
                _whatIfLumpSumText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfLumpSum(d);
                OnPropertyChanged(nameof(WhatIfLumpSumText));
            }
        }

        [JsonIgnore] private string _whatIfOffsetBalanceText = string.Empty;
        [JsonIgnore]
        public string WhatIfOffsetBalanceText
        {
            get => _whatIfOffsetBalanceText;
            set
            {
                _whatIfOffsetBalanceText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfOffsetBalance(d);
                OnPropertyChanged(nameof(WhatIfOffsetBalanceText));
            }
        }

        public void LoadWhatIfDefaults()
        {
            _whatIfRateDeltaText = SharedServiceCore.GetWhatIfRateDelta().ToString("F2");
            _whatIfExtraRepaymentText = SharedServiceCore.GetWhatIfExtraRepayment().ToString("F0");
            _whatIfLumpSumText = SharedServiceCore.GetWhatIfLumpSum().ToString("F0");
            _whatIfOffsetBalanceText = SharedServiceCore.GetWhatIfOffsetBalance().ToString("F0");
            OnPropertyChanged(nameof(WhatIfRateDeltaText));
            OnPropertyChanged(nameof(WhatIfExtraRepaymentText));
            OnPropertyChanged(nameof(WhatIfLumpSumText));
            OnPropertyChanged(nameof(WhatIfOffsetBalanceText));
        }

        #endregion

        #region Stepper Increments

        [JsonIgnore] private string _loanRateStepText = string.Empty;
        [JsonIgnore]
        public string LoanRateStepText
        {
            get => _loanRateStepText;
            set
            {
                _loanRateStepText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetLoanRateStep(d);
                OnPropertyChanged(nameof(LoanRateStepText));
            }
        }

        [JsonIgnore] private string _whatIfRateStepText = string.Empty;
        [JsonIgnore]
        public string WhatIfRateStepText
        {
            get => _whatIfRateStepText;
            set
            {
                _whatIfRateStepText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfRateStep(d);
                OnPropertyChanged(nameof(WhatIfRateStepText));
            }
        }

        [JsonIgnore] private string _whatIfMonthlyStepText = string.Empty;
        [JsonIgnore]
        public string WhatIfMonthlyStepText
        {
            get => _whatIfMonthlyStepText;
            set
            {
                _whatIfMonthlyStepText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfMonthlyStep(d);
                OnPropertyChanged(nameof(WhatIfMonthlyStepText));
            }
        }

        [JsonIgnore] private string _whatIfLumpSumStepText = string.Empty;
        [JsonIgnore]
        public string WhatIfLumpSumStepText
        {
            get => _whatIfLumpSumStepText;
            set
            {
                _whatIfLumpSumStepText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfLumpSumStep(d);
                OnPropertyChanged(nameof(WhatIfLumpSumStepText));
            }
        }

        [JsonIgnore] private string _whatIfOffsetStepText = string.Empty;
        [JsonIgnore]
        public string WhatIfOffsetStepText
        {
            get => _whatIfOffsetStepText;
            set
            {
                _whatIfOffsetStepText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetWhatIfOffsetStep(d);
                OnPropertyChanged(nameof(WhatIfOffsetStepText));
            }
        }

        [JsonIgnore] private string _growthRateStepText = string.Empty;
        [JsonIgnore]
        public string GrowthRateStepText
        {
            get => _growthRateStepText;
            set
            {
                _growthRateStepText = value;
                if (double.TryParse(value, out var d))
                    SharedServiceCore.SetGrowthRateStep(d);
                OnPropertyChanged(nameof(GrowthRateStepText));
            }
        }

        public void LoadStepperIncrements()
        {
            _loanRateStepText = SharedServiceCore.GetLoanRateStep().ToString("F2");
            _whatIfRateStepText = SharedServiceCore.GetWhatIfRateStep().ToString("F2");
            _whatIfMonthlyStepText = SharedServiceCore.GetWhatIfMonthlyStep().ToString("F0");
            _whatIfLumpSumStepText = SharedServiceCore.GetWhatIfLumpSumStep().ToString("F0");
            _whatIfOffsetStepText = SharedServiceCore.GetWhatIfOffsetStep().ToString("F0");
            _growthRateStepText = SharedServiceCore.GetGrowthRateStep().ToString("F2");
            OnPropertyChanged(nameof(LoanRateStepText));
            OnPropertyChanged(nameof(WhatIfRateStepText));
            OnPropertyChanged(nameof(WhatIfMonthlyStepText));
            OnPropertyChanged(nameof(WhatIfLumpSumStepText));
            OnPropertyChanged(nameof(WhatIfOffsetStepText));
            OnPropertyChanged(nameof(GrowthRateStepText));
        }

        #endregion

        private async void OnShareAppRequest()
        {
            try
            {
                await Share.RequestAsync(new ShareTextRequest
                {
                    Uri = SharedServiceCore.AppInformation?.AppShareLink ?? "https://www.yoursimpleapps.com", //TODO: Change this to your app link
                    Title = "Check out this app!"
                });
            }
            catch (Exception e)
            {
                _errorHandlingService.HandleException(e);
            }
        }

        private async void OnRateAppRequest()
        {
            try
            {
                await Launcher.Default.OpenAsync(SharedServiceCore.AppInformation.RateAppLink);
            }
            catch (Exception e)
            {
                _errorHandlingService.HandleException(e);
            }
        }
    }
}
