using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;

namespace LoanCalculatorMaui.Controls;

/// <summary>
/// Zero-cost stand-in for the old in-page premium popup. Setting <see cref="ShowPremiumBuyWindow"/>
/// forwards to <see cref="InAppPurchaseViewModel"/>, which <c>PremiumPromptCoordinator</c> turns
/// into <c>PremiumPromptPage</c>. See InAppPurchaseView.xaml.
/// </summary>
public partial class InAppPurchaseView : ContentView
{
    public InAppPurchaseView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Write-through to the view model, every time. It is deliberately not a BindableProperty: the
    /// page closes itself by clearing the view-model flag, which a bindable on this control would
    /// never hear about, so a second "show" would be a no-change write and silently do nothing.
    /// </summary>
    public bool ShowPremiumBuyWindow
    {
        get => ServiceLocator.GetService<InAppPurchaseViewModel>().ShowPremiumBuyWindow;
        set => ServiceLocator.GetService<InAppPurchaseViewModel>().ShowPremiumBuyWindow = value;
    }
}
