using System.ComponentModel;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;

namespace LoanCalculatorMaui.Controls;

public partial class PopupDisclaimerView : ContentView
{
    private readonly PopupDisclaimerViewModel _viewModel;

    public PopupDisclaimerView() : this(ServiceLocator.GetService<IErrorHandlingService>(), ServiceLocator.GetService<PopupDisclaimerViewModel>())
    {
    }

    private bool _built;

    public PopupDisclaimerView(IErrorHandlingService errorHandlingService, PopupDisclaimerViewModel viewModel)
    {
        _viewModel = viewModel;

        // The consent popup is a full-screen SfPopup whose content is inflated as soon as
        // BindingContext is set — measured at ~125 ms for InitializeComponent plus ~330 ms for the
        // BindingContext step, on every launch, for a popup that is only ever needed until the user
        // accepts once. IsPopupRequired is cached by the splash pre-warm, so this read is free, and
        // it returns true until storage is ready, so the safe default is still to build.
        if (_viewModel.IsPopupRequired)
            BuildContent();
        else
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PopupDisclaimerViewModel.IsPopupRequired) || !_viewModel.IsPopupRequired)
            return;

        // Required again after having been accepted (not reachable today — nothing sets it back to
        // true — but cheap to honour rather than leave the consent gate silently missing).
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        MainThread.BeginInvokeOnMainThread(BuildContent);
    }

    private void BuildContent()
    {
        if (_built) return;
        _built = true;

        using (LoanCalculatorMaui.Extensions.PerfTrace.Measure("    ctl PopupDisclaimerView.InitializeComponent")) InitializeComponent();

        using (LoanCalculatorMaui.Extensions.PerfTrace.Measure("    ctl PopupDisclaimerView set BindingContext"))
        {
            _viewModel.TriggerChange();
            BindingContext = _viewModel;
        }

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, EventArgs e)
    {
        try
        {
            await Task.Delay(3000);
        }
        catch (Exception exception)
        {
            // ignored
        }
        finally
        {
            _viewModel.IsActive = true;
        }

    }
}