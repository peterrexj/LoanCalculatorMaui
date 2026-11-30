using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;
using LoanCalculatorMaui.Controls;

namespace LoanCalculatorMaui.View;

/// <summary>
/// Compares two loans, either of which may be the loan currently on the Loan tab or any saved
/// loan. Read-only: both sides are <see cref="SavedLoan"/> snapshots, so nothing here can alter
/// the live <see cref="LoanViewModel"/>.
/// </summary>
public partial class CompareLoansPage : ContentPage
{
    private const string CurrentName = "Current inputs";

    private readonly LoanViewModel _loanViewModel;
    private readonly SavedLoanStore _store;
    private readonly IErrorHandlingService _errors;

    private List<SavedLoan> _options = new();   // [0] is the live loan, the rest are saved
    private int _a;
    private int _b = 1;
    private bool _isClosing;

    public CompareLoansPage(LoanViewModel loanViewModel, SavedLoanStore store, IErrorHandlingService errors)
    {
        InitializeComponent();
        _loanViewModel = loanViewModel;
        _store = store;
        _errors = errors;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var saved = await _store.LoadAsync();
            _options = new List<SavedLoan> { SavedLoanMapper.Capture(_loanViewModel, CurrentName) };
            _options.AddRange(saved);

            // Default: the loan on screen against the most recent saved one.
            _a = 0;
            _b = _options.Count > 1 ? 1 : 0;
            Render();
        }
        catch (Exception ex) { _errors.HandleException(ex); }
    }

    protected override bool OnBackButtonPressed()
    {
        Close();
        return true;
    }

    private void OnClose(object? sender, EventArgs e) => Close();

    private async void Close()
    {
        if (_isClosing) return;
        _isClosing = true;
        try { if (Navigation.ModalStack.Count > 0) await Navigation.PopModalAsync(); }
        catch (Exception ex) { _errors.HandleException(ex); }
    }

    private async void OnPickA(object? sender, TappedEventArgs e) { var i = await Pick("Plan A"); if (i >= 0) { _a = i; Render(); } }
    private async void OnPickB(object? sender, TappedEventArgs e) { var i = await Pick("Plan B"); if (i >= 0) { _b = i; Render(); } }

    private async Task<int> Pick(string title)
    {
        var labels = _options.Select(o => o.Name).ToArray();
        var chosen = await DisplayActionSheet(title, "Cancel", null, labels);
        if (string.IsNullOrEmpty(chosen) || chosen == "Cancel") return -1;
        return Array.IndexOf(labels, chosen);
    }

    // ── Rendering ────────────────────────────────────────────────────────────

    private void Render()
    {
        var a = _options[_a];
        var b = _options[_b];
        NameA.Text = a.Name;
        NameB.Text = b.Name;

        var sym = _loanViewModel.CurrencySymbol ?? "$";
        var cmp = new LoanComparison(a, b, sym);

        Body.Children.Clear();
        Body.Children.Add(BuildVerdict(cmp));
        if (cmp.IsComparable)
        {
            Body.Children.Add(BuildPlans(cmp));
            Body.Children.Add(BuildDetails(cmp));
        }
    }

    /// <summary>The headline sentence, its trade-off, and the two total costs as bars.</summary>
    private Border BuildVerdict(LoanComparison cmp)
    {
        var stack = new VerticalStackLayout { Spacing = 8 };

        var headline = Txt(cmp.Headline, "FontSizeLarge", bold: true);
        headline.AutomationId = "CompareHeadline";
        stack.Children.Add(headline);

        if (!string.IsNullOrEmpty(cmp.SubHeadline))
            stack.Children.Add(Txt(cmp.SubHeadline, "FontSizeBody", opacity: 0.8));

        if (cmp.IsComparable)
        {
            var max = Math.Max(cmp.A.TotalRepaid, cmp.B.TotalRepaid);
            stack.Children.Add(Txt("TOTAL REPAID OVER THE LOAN", "FontSizeXS", opacity: 0.7, margin: new Thickness(0, 4, 0, 0)));
            stack.Children.Add(CostBar("A", cmp.A, max, cmp.CheaperOverall == ComparisonWinner.A, cmp.Symbol));
            stack.Children.Add(CostBar("B", cmp.B, max, cmp.CheaperOverall == ComparisonWinner.B, cmp.Symbol));
        }

        var card = new Border
        {
            Padding = new Thickness(14, 12),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(14) },
            StrokeThickness = 1.5,
            AutomationId = "CompareVerdict",
            Content = stack,
        };
        card.SetDynamicResource(Border.BackgroundProperty, "LoanAppHeroBackgroundBrush");
        card.SetDynamicResource(Border.StrokeProperty, "LoanAppHeroBorderBrush");
        return card;
    }

    /// <summary>
    /// "A · Home 6%  ▇▇▇▇▇▇▇▇  $1,019,000". These bars compare TOTAL COST between the two loans, so
    /// they take each plan's own colour (A blue, B violet): teal and amber already mean principal
    /// and interest in the split bars below, and reusing them here made the two kinds of bar
    /// indistinguishable. The cheaper loan is solid and tagged "lowest" in words; the other is faded.
    /// </summary>
    private Microsoft.Maui.Controls.View CostBar(string tag, SavedLoan loan, double max, bool cheaper, string sym)
    {
        var share = max > 0 ? Math.Clamp(loan.TotalRepaid / max, 0.04, 1) : 0;

        var fill = new BoxView { CornerRadius = 4, HeightRequest = 10, Opacity = cheaper ? 1 : 0.55 };
        fill.SetDynamicResource(BoxView.BackgroundColorProperty, PlanColorKey(tag));
        fill.SetDynamicResource(BoxView.ColorProperty, PlanColorKey(tag));

        var track = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(new GridLength(share, GridUnitType.Star)), new ColumnDefinition(new GridLength(1 - share + 0.0001, GridUnitType.Star)) },
            VerticalOptions = LayoutOptions.Center,
        };
        track.Add(fill, 0, 0);

        var row = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }, RowSpacing = 3 };
        var caption = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        var who = Txt($"{tag} · {loan.Name}", "FontSizeSmall", bold: true);
        who.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, PlanTextColorKey(tag));
        caption.Add(who, 0, 0);
        caption.Add(Txt($"{sym}{loan.TotalRepaid:N0}{(cheaper ? "  ✓ lowest" : string.Empty)}", "FontSizeSmall", bold: true), 1, 0);
        row.Add(caption, 0, 0);
        row.Add(track, 0, 1);
        return row;
    }

    /// <summary>The two plans side by side: what each costs per month and in total.</summary>
    private Microsoft.Maui.Controls.View BuildPlans(LoanComparison cmp)
    {
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 10,
        };
        grid.Add(PlanCard("A", cmp.A, cmp, cmp.CheaperOverall == ComparisonWinner.A), 0, 0);
        grid.Add(PlanCard("B", cmp.B, cmp, cmp.CheaperOverall == ComparisonWinner.B), 1, 0);
        return grid;
    }

    private static string PlanTextColorKey(string tag) => tag == "A" ? "LoanAppComparePlanATextColor" : "LoanAppComparePlanBTextColor";

    private static string PlanColorKey(string tag) => tag == "A" ? "LoanAppComparePlanAColor" : "LoanAppComparePlanBColor";

    private static string PeriodWord(SavedLoan l) => l.FrequencyIndex switch { 1 => "fortnight", 2 => "week", _ => "month" };

    private Border PlanCard(string tag, SavedLoan loan, LoanComparison cmp, bool cheaper)
    {
        var stack = new VerticalStackLayout { Spacing = 4 };
        var heading = Txt($"PLAN {tag}{(cheaper ? "  ·  ✓ lowest total" : string.Empty)}", "FontSizeXS", bold: true);
        heading.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, PlanTextColorKey(tag));
        stack.Children.Add(heading);
        // The real payment, in its own period. The monthly equivalent is a secondary line, shown only
        // when the two plans repay at different frequencies and the big figures are not like for like.
        stack.Children.Add(Txt($"{cmp.Symbol}{loan.PaymentPerPeriod:N0}", "FontSizeXL", bold: true));
        stack.Children.Add(Txt($"per {PeriodWord(loan)}", "FontSizeSmall", opacity: 0.7));
        if (cmp.FrequenciesDiffer)
            stack.Children.Add(Txt($"≈ {cmp.Symbol}{LoanComparison.MonthlyEquivalent(loan):N0} per month", "FontSizeSmall", opacity: 0.8));
        stack.Children.Add(new BoxView { HeightRequest = 4, Color = Colors.Transparent, BackgroundColor = Colors.Transparent });
        stack.Children.Add(Txt($"{cmp.Symbol}{loan.TotalRepaid:N0} total", "FontSizeSmall", bold: true));
        stack.Children.Add(Txt($"{cmp.Symbol}{loan.DepositAmount:N0} deposit", "FontSizeSmall", opacity: 0.8));
        if (loan.RunningCostMonthly > 0)
            stack.Children.Add(Txt($"+ {cmp.Symbol}{loan.RunningCostMonthly:N0} running costs / month", "FontSizeSmall", opacity: 0.8));
        stack.Children.Add(Txt($"{cmp.Symbol}{loan.TotalInterest:N0} interest", "FontSizeSmall", opacity: 0.8));
        // The bar is where this plan's repayments go, so say so, and label both ends in words
        // (principal vs interest) rather than leave two colours to be decoded.
        stack.Children.Add(Txt("WHERE REPAYMENTS GO", "FontSizeXS", opacity: 0.7, margin: new Thickness(0, 6, 0, 0)));
        stack.Children.Add(new PrincipalInterestSplitBar
        {
            BarHeight = 6,
            ShowLabels = true,
            InterestShare = loan.InterestShare,
            PrincipalText = $"Principal {1 - loan.InterestShare:P0}",
            InterestText = $"Interest {loan.InterestShare:P0}",
        });

        var card = new Border
        {
            Style = (Style)Application.Current!.Resources["FormCardStyle"],
            Margin = new Thickness(0),
            Padding = new Thickness(12),
            AutomationId = $"ComparePlan{tag}",
            Content = stack,
        };
        card.SetDynamicResource(Border.StrokeProperty, PlanColorKey(tag));
        card.StrokeThickness = cheaper ? 2.5 : 1.5;
        return card;
    }

    /// <summary>The full table. The better figure on each row is bold and in the positive colour.</summary>
    private Microsoft.Maui.Controls.View BuildDetails(LoanComparison cmp)
    {
        var stack = new VerticalStackLayout { Spacing = 0 };
        stack.Children.Add(Txt("DETAILS", "FontSizeXS", opacity: 0.7, margin: new Thickness(0, 0, 0, 6)));

        var table = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(1.3, GridUnitType.Star)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
            },
            RowSpacing = 10,
            ColumnSpacing = 6,
        };

        var rows = cmp.Rows;
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        table.Add(Txt("", "FontSizeSmall"), 0, 0);
        var headA = Txt("A", "FontSizeSmall", bold: true, align: TextAlignment.End);
        headA.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, PlanTextColorKey("A"));
        var headB = Txt("B", "FontSizeSmall", bold: true, align: TextAlignment.End);
        headB.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, PlanTextColorKey("B"));
        table.Add(headA, 1, 0);
        table.Add(headB, 2, 0);

        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var rowIndex = i + 1;
            table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            table.Add(Txt(r.Label, "FontSizeSmall", opacity: 0.75), 0, rowIndex);
            table.Add(Value(r.A, r.Better == ComparisonWinner.A), 1, rowIndex);
            table.Add(Value(r.B, r.Better == ComparisonWinner.B), 2, rowIndex);
        }

        stack.Children.Add(table);

        var card = new Border
        {
            Style = (Style)Application.Current!.Resources["FormCardStyle"],
            Margin = new Thickness(0),
            AutomationId = "CompareDetails",
            Content = stack,
        };
        return card;
    }

    private Label Value(string text, bool better)
    {
        var l = Txt(text, "FontSizeSmall", bold: better, align: TextAlignment.End);
        if (better) l.SetDynamicResource(Microsoft.Maui.Controls.Label.TextColorProperty, "LoanAppPositiveValueColor");
        return l;
    }

    private static Label Txt(string text, string sizeKey, bool bold = false, double opacity = 1,
        TextAlignment align = TextAlignment.Start, Thickness? margin = null)
    {
        var label = new Label
        {
            Text = text,
            FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
            Opacity = opacity,
            HorizontalTextAlignment = align,
            Margin = margin ?? Thickness.Zero,
        };
        return label.With(sizeKey);
    }
}
