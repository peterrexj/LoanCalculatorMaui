using System.ComponentModel;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;
using LoanCalculatorMaui.View;

namespace LoanCalculatorMaui.Services;

/// <summary>
/// Pushes <see cref="PremiumPromptPage"/> when <see cref="InAppPurchaseViewModel.ShowPremiumBuyWindow"/>
/// becomes true and pops it when it becomes false.
/// </summary>
/// <remarks>
/// One subscription for the whole app, instead of an SfPopup declared on every page. Everything
/// that used to ask for the popup — the pages' <c>PremiumWindow.ShowPremiumBuyWindow = true</c>
/// and AppShell's navigation guard — ends up setting that one view-model flag, so none of them had
/// to change. The reconcile loop exists because the flag can flip while a push or pop is still
/// animating; it always converges on the flag's current value.
/// </remarks>
internal static class PremiumPromptCoordinator
{
    private static bool _attached;
    private static bool _reconciling;
    private static PremiumPromptPage? _page;

    public static void Attach()
    {
        if (_attached) return;
        _attached = true;

        var viewModel = ServiceLocator.GetService<InAppPurchaseViewModel>();
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private static void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(InAppPurchaseViewModel.ShowPremiumBuyWindow)) return;

        // Some callers set the flag from a background thread (Settings does, inside Task.Run).
        MainThread.BeginInvokeOnMainThread(() => _ = ReconcileAsync());
    }

    private static async Task ReconcileAsync()
    {
        if (_reconciling) return;
        _reconciling = true;

        try
        {
            var viewModel = ServiceLocator.GetService<InAppPurchaseViewModel>();
            var navigation = Shell.Current?.Navigation ?? Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
            if (navigation is null) return;

            // Loop until what is on screen matches the flag, because it may have flipped again
            // while an await below was in flight.
            while (viewModel.ShowPremiumBuyWindow != (_page is not null))
            {
                if (viewModel.ShowPremiumBuyWindow)
                {
                    var page = ServiceLocator.GetService<PremiumPromptPage>();
                    if (page is null) return;

                    _page = page;
                    await navigation.PushModalAsync(page);
                }
                else
                {
                    var page = _page!;
                    _page = null;

                    if (navigation.ModalStack.Contains(page))
                        await navigation.PopModalAsync(animated: false);
                }
            }
        }
        catch (Exception ex)
        {
            _page = null;
            ServiceLocator.GetService<IErrorHandlingService>()?.HandleException(ex);
        }
        finally
        {
            _reconciling = false;
        }
    }
}
