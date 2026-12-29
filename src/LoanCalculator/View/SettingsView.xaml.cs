using LoanCalculator.Core.Helper;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;

namespace LoanCalculatorMaui.View;

public partial class SettingsView : ContentPage
{
    private readonly IErrorHandlingService _errorHandlingService;
    private readonly SettingsViewModel _viewModel;

    public SettingsView(
        IErrorHandlingService errorHandlingService,
        SettingsViewModel viewModel)
    {
        using (LoanCalculatorMaui.Extensions.PerfTrace.Measure("SettingsView.InitializeComponent")) InitializeComponent();

        _errorHandlingService = errorHandlingService;
        _viewModel = viewModel;
        _viewModel.IsPageBusy = true;

        BindingContext = _viewModel;

        // The two info popups (Disclaimer, Privacy Policy) are SfPopups declared as templates in this
        // page's Resources and created the first time their flag turns true — they used to be built
        // with the page whether or not they were ever opened. The four expander bodies are likewise
        // created on first expand (OnSettingsExpanderExpanding). Same technique as WhatIfView's
        // Projection tab and BudgetView's tabs; none of the names inside are referenced from here.
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        if (_viewModel.IsPopupRequired) BuildInto(DisclaimerPopupHost, "SettingsDisclaimerPopupTemplate");
        if (_viewModel.IsPrivacyPopupRequired) BuildInto(PrivacyPopupHost, "SettingsPrivacyPopupTemplate");
    }

    private bool _licencesOpen;

    private async void OnLicencesTapped(object? sender, EventArgs e)
    {
        if (_licencesOpen) return;
        _licencesOpen = true;
        try
        {
            var page = new LicencesPage();
            await Navigation.PushModalAsync(page);
            await page.Completion;
        }
        catch (Exception ex)
        {
            _errorHandlingService.HandleException(ex);
        }
        finally
        {
            _licencesOpen = false;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.IsPopupRequired) && _viewModel.IsPopupRequired)
            MainThread.BeginInvokeOnMainThread(() => BuildInto(DisclaimerPopupHost, "SettingsDisclaimerPopupTemplate"));
        else if (e.PropertyName == nameof(SettingsViewModel.IsPrivacyPopupRequired) && _viewModel.IsPrivacyPopupRequired)
            MainThread.BeginInvokeOnMainThread(() => BuildInto(PrivacyPopupHost, "SettingsPrivacyPopupTemplate"));
    }

    /// <summary>
    /// Creates a body from a Resources template the first time it is needed. Idempotent: the
    /// expanders raise Expanding on every expand, and the popup flags can be set repeatedly.
    /// </summary>
    private void BuildInto(ContentView host, string templateKey)
    {
        if (host.Content is not null) return;

        using (LoanCalculatorMaui.Extensions.PerfTrace.Measure($"SettingsView lazy build: {templateKey}"))
            host.Content = (Microsoft.Maui.Controls.View)((DataTemplate)Resources[templateKey]).CreateContent();
    }

    private void OnSettingsExpanderExpanding(object? sender, EventArgs e)
    {
        try
        {
            // Each lazy expander holds an empty ContentView whose ClassId is its template key.
            if (sender is Syncfusion.Maui.Expander.SfExpander { Content: ContentView host } && !string.IsNullOrEmpty(host.ClassId))
                BuildInto(host, host.ClassId);
        }
        catch (Exception ex)
        {
            _errorHandlingService.HandleException(ex);
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Ensure LoanViewModel reflects the latest Australian mode setting
        var loanViewModel = ServiceLocator.GetService<LoanViewModel>();
        if (loanViewModel != null)
            loanViewModel.IsAustralianModeEnabled = _viewModel.IsAustralianModeEnabled;
    }

    protected override void OnAppearing()
    {
        try
        {
            PageHelper.PageIsLoading();

            base.OnAppearing();

            // No Task.Delay here any more. It was "Delay to allow UI to load", which made sense
            // while LoadDataSet went to disk — it let the busy flag render before the read. That
            // read was dead code (see LoadDataSet), so the delay was 100 ms of latency added to
            // every single visit to guard work that no longer happens.
            //
            // It could not have helped the symptom it looked like it was for either: this page is
            // declared in AppShell.xaml as ContentTemplate="{DataTemplate localview:SettingsView}",
            // so Shell constructs the whole page on the first tab tap and OnAppearing does not run
            // until that construction is already finished. Anything slow about the first visit has
            // happened before the first line here executes.
            LoadDataSet();

#if IOS || MACCATALYST
            // Syncfusion 33.2.6 stacks a touch-enabled drawing layer over expander headers on
            // iOS, so taps are accepted and dropped. Same defect family as the tab strip and the
            // segmented control — see SyncfusionIosTouchFix. None of these expanders have an
            // x:Name, so the fix walks the page for them.
            LoanCalculatorMaui.Extensions.SyncfusionIosTouchFix.ApplyToExpanders(this);

#endif
        }
        catch (Exception ex)
        {
            _errorHandlingService.HandleException(ex);
        }
        finally
        {
            _viewModel.IsPageBusy = false;
        }
    }

    private void LoadDataSet()
    {
        try
        {
            // This used to read settingsdata.json via SharedServiceCore.LoadDataFile<SettingsViewModel>()
            // on every appearance and then DISCARD the result — the local was never used, under a
            // comment reading "placeholder for the data to be loaded". LoadDataFile has no side
            // effect beyond LocalStorage.Initialize(), so it was a file read plus a full
            // deserialisation of this view model bought for nothing. SettingsViewModel is a DI
            // singleton already populated by the time the page is reachable.
            //
            // With that gone nothing here touches disk, so the two Task.Runs and the Task.WhenAll
            // went with it: scheduling thread-pool work to assign one string costs more than the
            // assignment.
            if (_viewModel.SelectedTheme == null)
            {
                _viewModel.SelectedTheme = _viewModel.Themes.First(f => f == SharedServiceCore.DefaultAppTheme.ToString());
            }

            _viewModel.RefreshProperties();

            _viewModel.LoadSelectedCurrency();
        }
        catch (Exception ex)
        {
            _errorHandlingService.HandleException(ex);
        }
        finally
        {
            PageHelper.PageLoadingComplete();
        }
    }

    // ── Text size chips ──────────────────────────────────────────────────────
    //
    // Four plain taps rather than one combo-box selection. SelectedTextSize's setter already
    // guards against redundant writes (isUpdating / unchanged-value checks — see
    // SettingsViewModel), so tapping the chip that is already selected is a harmless no-op.

    private void OnTextSizeSmallTapped(object? sender, TappedEventArgs e) => _viewModel.SelectedTextSize = "Small";

    private void OnTextSizeDefaultTapped(object? sender, TappedEventArgs e) => _viewModel.SelectedTextSize = "Default";

    private void OnTextSizeLargeTapped(object? sender, TappedEventArgs e) => _viewModel.SelectedTextSize = "Large";

    private void OnTextSizeExtraLargeTapped(object? sender, TappedEventArgs e) => _viewModel.SelectedTextSize = "Extra Large";

    private void OnDefaultLoanTermDecrement(object? sender, EventArgs e)
    {
        var v = _viewModel.DefaultLoanTermYears - 1;
        if (v >= SharedServiceCore.MinLoanTermYears) _viewModel.DefaultLoanTermYears = v;
    }

    private void OnDefaultLoanTermIncrement(object? sender, EventArgs e)
    {
        var v = _viewModel.DefaultLoanTermYears + 1;
        if (v <= _viewModel.MaxLoanTermYears) _viewModel.DefaultLoanTermYears = v;
    }

    private void OnMaxLoanTermDecrement(object? sender, EventArgs e)
    {
        var v = _viewModel.MaxLoanTermYears - 1;
        if (v >= SharedServiceCore.MinConfigurableMaxLoanTermYears) _viewModel.MaxLoanTermYears = v;
    }

    private void OnMaxLoanTermIncrement(object? sender, EventArgs e)
    {
        var v = _viewModel.MaxLoanTermYears + 1;
        if (v <= SharedServiceCore.AbsoluteMaxLoanTermYears) _viewModel.MaxLoanTermYears = v;
    }

    private void OnDefaultProjectionYearsDecrement(object? sender, EventArgs e)
    {
        var v = _viewModel.DefaultProjectionYears - 1;
        if (v >= 1) _viewModel.DefaultProjectionYears = v;
    }

    private void OnDefaultProjectionYearsIncrement(object? sender, EventArgs e)
    {
        var v = _viewModel.DefaultProjectionYears + 1;
        if (v <= _viewModel.MaxProjectionYears) _viewModel.DefaultProjectionYears = v;
    }

    private void OnMaxProjectionYearsDecrement(object? sender, EventArgs e)
    {
        var v = _viewModel.MaxProjectionYears - 1;
        if (v >= 5) _viewModel.MaxProjectionYears = v;
    }

    private void OnMaxProjectionYearsIncrement(object? sender, EventArgs e)
    {
        var v = _viewModel.MaxProjectionYears + 1;
        if (v <= 50) _viewModel.MaxProjectionYears = v;
    }

    private async void OnPremiumShow_Clicked(object? sender, EventArgs e)
    {
        try
        {
            await Task.Run(() => PremiumWindow.ShowPremiumBuyWindow = true);
        }
        catch (Exception ex)
        {
            _errorHandlingService.HandleException(ex);
        }
    }
}