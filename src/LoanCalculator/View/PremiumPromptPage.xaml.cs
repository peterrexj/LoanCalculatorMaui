using LoanCalculator.Core.Models.ViewModels.PrimaryModels;

namespace LoanCalculatorMaui.View;

/// <summary>
/// The premium offer. Shown and closed by <see cref="Services.PremiumPromptCoordinator"/> in
/// response to <see cref="InAppPurchaseViewModel.ShowPremiumBuyWindow"/>, so the view model stays
/// the single source of truth: purchase/restore success clears the flag and the page goes away,
/// and every way of leaving the page clears it again so a later "show" is a real change.
/// </summary>
public partial class PremiumPromptPage : ContentPage
{
    private readonly InAppPurchaseViewModel _viewModel;

    public PremiumPromptPage(InAppPurchaseViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    /// <summary>Android BACK is "Continue with current version", as it was for the popup.</summary>
    protected override bool OnBackButtonPressed()
    {
        _viewModel.ShowPremiumBuyWindow = false;
        return true;
    }

    /// <summary>
    /// Covers every route that does not go through the view model — the iPad/MacCatalyst sheet
    /// swipe, or the coordinator popping us. Left set, the flag would stay true and the next
    /// request to show the offer would be a no-change write that does nothing.
    /// </summary>
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        if (_viewModel.ShowPremiumBuyWindow)
            _viewModel.ShowPremiumBuyWindow = false;
    }
}
