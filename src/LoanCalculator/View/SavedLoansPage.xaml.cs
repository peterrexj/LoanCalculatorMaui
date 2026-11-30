using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;
using LoanCalculatorMaui.Controls;

namespace LoanCalculatorMaui.View;

/// <summary>
/// Lists the user's saved loans; tapping one loads it into the live <see cref="LoanViewModel"/>.
/// Modal, and handles every dismissal route (button, Android BACK, iPad sheet swipe via
/// OnDisappearing) so the launcher's re-entry latch is always cleared — same shape as
/// <c>LoanDetailsPage</c>.
/// </summary>
public partial class SavedLoansPage : ContentPage
{
    private readonly LoanViewModel _loanViewModel;
    private readonly SavedLoanStore _store;
    private readonly IAlertService _alerts;
    private readonly IErrorHandlingService _errors;

    private readonly TaskCompletionSource<bool> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private IReadOnlyList<SavedLoan> _loans = Array.Empty<SavedLoan>();
    private bool _isClosing;

    public SavedLoansPage(LoanViewModel loanViewModel, SavedLoanStore store, IAlertService alerts, IErrorHandlingService errors)
    {
        InitializeComponent();
        _loanViewModel = loanViewModel;
        _store = store;
        _alerts = alerts;
        _errors = errors;
    }

    /// <summary>Completes on dismissal; <c>true</c> when a loan was loaded into the model.</summary>
    public Task<bool> Completion => _completion.Task;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _completion.TrySetResult(false);
    }

    protected override bool OnBackButtonPressed()
    {
        Dismiss(false);
        return true;
    }

    private void OnClose(object? sender, EventArgs e) => Dismiss(false);

    private async void Dismiss(bool loaded)
    {
        if (_isClosing) return;
        _isClosing = true;
        try
        {
            _completion.TrySetResult(loaded);
            if (Navigation.ModalStack.Count > 0) await Navigation.PopModalAsync();
        }
        catch (Exception ex) { _errors.HandleException(ex); }
    }

    private async Task ReloadAsync()
    {
        try
        {
            _loans = await _store.LoadAsync();
            Render();
        }
        catch (Exception ex) { _errors.HandleException(ex); }
    }

    private void Render()
    {
        var premium = SharedServiceCore.IsPremiumUser();
        LimitNote.Text = premium
            ? $"{_loans.Count} saved"
            : $"{_loans.Count} of {SavedLoanStore.FreeLimit} saved · premium is unlimited";
        EmptyNote.IsVisible = _loans.Count == 0;

        Rows.Children.Clear();
        foreach (var loan in _loans) Rows.Children.Add(BuildRow(loan));
    }

    private Microsoft.Maui.Controls.View BuildRow(SavedLoan loan)
    {
        var sym = _loanViewModel.CurrencySymbol ?? "$";
        var freq = loan.FrequencyIndex switch { 1 => "fortnight", 2 => "week", _ => "month" };
        var id = loan.Id;

        Label Text(string text, string size, bool bold = false, double opacity = 1) => new Label
        {
            Text = text,
            FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
            Opacity = opacity,
        }.With(size);

        var title = Text(loan.Name, "FontSizeBody", bold: true);
        var detail = Text($"{sym}{loan.LoanAmount:N0} loan · {loan.InterestRate:0.##}% · {loan.TermInYears} yrs", "FontSizeSmall", opacity: 0.7);
        var payment = Text($"{sym}{loan.PaymentPerPeriod:N0} / {freq}", "FontSizeBody", bold: true);
        var paidOff = Text($"Paid off {loan.PaidOffOn:MMM yyyy}", "FontSizeSmall", opacity: 0.7);

        var bar = new PrincipalInterestSplitBar { BarHeight = 6, ShowLabels = false, InterestShare = loan.InterestShare };

        var key = RowKey(loan.Name);
        var rename = ActionChip("Rename", $"SavedLoanRename_{key}", async () => await RenameAsync(loan));
        var delete = ActionChip("Delete", $"SavedLoanDelete_{key}", async () => await DeleteAsync(loan), destructive: true);

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
            RowSpacing = 4,
            ColumnSpacing = 8,
        };
        grid.Add(title, 0, 0);
        grid.Add(payment, 1, 0);
        grid.Add(detail, 0, 1);
        grid.Add(paidOff, 1, 1);
        grid.Add(bar, 0, 2); Grid.SetColumnSpan(bar, 2);
        bar.Margin = new Thickness(0, 4);
        var actions = new HorizontalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.End, Margin = new Thickness(0, 4, 0, 0), Children = { rename, delete } };
        grid.Add(actions, 0, 3); Grid.SetColumnSpan(actions, 2);

        var card = new Border
        {
            Style = (Style)Application.Current!.Resources["FormCardStyle"],
            Margin = new Thickness(0),
            AutomationId = $"SavedLoanRow_{RowKey(loan.Name)}",
            Content = grid,
        };

        // Tap loads; the two buttons swallow their own taps.
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await LoadAsync(loan);
        card.GestureRecognizers.Add(tap);
        return card;
    }

    /// <summary>
    /// Name made safe for an AutomationId: letters and digits only, everything else <c>_</c>. On
    /// Android the id becomes a view resource-id, and names like "Loan 5.1% · 30y" are not something
    /// to hand it. The UI tests build the same key (SavedLoansPage page object) — keep them in step.
    /// </summary>
    internal static string RowKey(string name) =>
        new(name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

    /// <summary>
    /// A chip (outline + tinted fill, like the Loan page's frequency chips) around a real
    /// <see cref="Button"/>. The button stays a button so its tap is consumed and never also loads
    /// the row; the tint is its own BoxView layer because BackgroundColor on a Border does not paint.
    /// </summary>
    private Microsoft.Maui.Controls.View ActionChip(string text, string automationId, Func<Task> action, bool destructive = false)
    {
        var colorKey = destructive ? "LoanAppNegativeValueColor" : "LoanAppDefaultForegroundColor";

        var button = new Button
        {
            Text = text,
            BackgroundColor = Colors.Transparent,
            FontAttributes = FontAttributes.Bold,
            Padding = new Thickness(12, 0),
            MinimumHeightRequest = 30,
            AutomationId = automationId,
        };
        button.SetDynamicResource(Button.TextColorProperty, colorKey);
        button.SetDynamicResource(Button.FontSizeProperty, "FontSizeSmall");
        button.SetDynamicResource(Button.FontFamilyProperty, "DefaultFontFamily");
        button.Clicked += async (_, _) => await action();

        var tint = new BoxView { Opacity = destructive ? 0.10 : 0.14 };
        tint.SetDynamicResource(BoxView.BackgroundColorProperty, colorKey);

        var chip = new Border
        {
            Padding = 0,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(14) },
            Content = new Grid { Children = { tint, button } },
        };
        chip.SetDynamicResource(Border.StrokeProperty, destructive ? "LoanAppNegativeValueColor" : "LoanAppHeroBorderStart");
        return chip;
    }

    private Task LoadAsync(SavedLoan loan)
    {
        try
        {
            if (SavedLoanMapper.Apply(_loanViewModel, loan))
                Dismiss(true);
        }
        catch (Exception ex) { _errors.HandleException(ex); }
        return Task.CompletedTask;
    }

    private bool _isCompareOpen;

    private void OnCompareTapped(object? sender, TappedEventArgs e) => OnCompare(sender, EventArgs.Empty);

    private async void OnCompare(object? sender, EventArgs e)
    {
        if (_isCompareOpen) return;
        _isCompareOpen = true;
        try
        {
            if (_loans.Count == 0)
            {
                await _alerts.ShowAlertAsync("Nothing to compare",
                    "Save a loan first, then compare it with your current inputs or another saved loan.", "OK");
                return;
            }

            var page = ServiceLocator.GetService<CompareLoansPage>();
            if (page is null) return;
            await Navigation.PushModalAsync(page);
        }
        catch (Exception ex) { _errors.HandleException(ex); }
        finally { _isCompareOpen = false; }
    }

    private async void OnSaveCurrent(object? sender, EventArgs e)
    {
        try
        {
            if (!SavedLoanStore.CanSaveAnother(_loans.Count, SharedServiceCore.IsPremiumUser()))
            {
                await _alerts.ShowAlertAsync("Saved loan limit",
                    $"The free version keeps {SavedLoanStore.FreeLimit} saved loans. Delete one, or upgrade to premium for unlimited.", "OK");
                return;
            }

            var suggestion = $"Loan {_loanViewModel.InterestRate:0.##}% · {_loanViewModel.LoanTermInYears}y";
            var name = await DisplayPromptAsync("Save loan", "Name this loan", "Save", "Cancel", initialValue: suggestion, maxLength: 40);
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();

            var existing = _loans.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
            Guid? id = null;
            if (existing != null)
            {
                var update = await _alerts.ShowConfirmationAsync("Update loan?",
                    $"“{existing.Name}” already exists. Replace it with the current figures?", "Update", "Cancel");
                if (!update) return;
                id = existing.Id;
            }

            await _store.UpsertAsync(SavedLoanMapper.Capture(_loanViewModel, name, id));
            await ReloadAsync();
        }
        catch (Exception ex) { _errors.HandleException(ex); }
    }

    private async Task RenameAsync(SavedLoan loan)
    {
        try
        {
            var name = await DisplayPromptAsync("Rename loan", "New name", "Save", "Cancel", initialValue: loan.Name, maxLength: 40);
            if (string.IsNullOrWhiteSpace(name)) return;
            await _store.RenameAsync(loan.Id, name.Trim());
            await ReloadAsync();
        }
        catch (Exception ex) { _errors.HandleException(ex); }
    }

    private async Task DeleteAsync(SavedLoan loan)
    {
        try
        {
            if (!await _alerts.ShowConfirmationAsync("Delete loan?", $"Delete “{loan.Name}”? This cannot be undone.", "Delete", "Cancel")) return;
            await _store.DeleteAsync(loan.Id);
            await ReloadAsync();
        }
        catch (Exception ex) { _errors.HandleException(ex); }
    }
}

internal static class LabelStyling
{
    /// <summary>Applies the shared label look: theme font, a size token, foreground colour.</summary>
    public static Label With(this Label label, string sizeKey)
    {
        label.SetDynamicResource(Label.FontFamilyProperty, "DefaultFontFamily");
        label.SetDynamicResource(Label.FontSizeProperty, sizeKey);
        label.SetDynamicResource(Label.TextColorProperty, "LoanAppDefaultForegroundColor");
        return label;
    }
}
