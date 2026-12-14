namespace LoanCalculatorMaui.Controls;

/// <summary>
/// A single-line principal / interest split. Bind <see cref="InterestShare"/> (0..1) and the two
/// labels; the principal segment is always the exact complement, so the bar is never over- or
/// under-filled by rounding.
/// </summary>
public partial class PrincipalInterestSplitBar : ContentView
{
    public static readonly BindableProperty InterestShareProperty =
        BindableProperty.Create(nameof(InterestShare), typeof(double), typeof(PrincipalInterestSplitBar), 0.0,
            propertyChanged: (b, _, _) => ((PrincipalInterestSplitBar)b).ApplyShare());

    public static readonly BindableProperty PrincipalTextProperty =
        BindableProperty.Create(nameof(PrincipalText), typeof(string), typeof(PrincipalInterestSplitBar), string.Empty,
            propertyChanged: (b, _, n) => ((PrincipalInterestSplitBar)b).PrincipalLabel.Text = n as string);

    public static readonly BindableProperty InterestTextProperty =
        BindableProperty.Create(nameof(InterestText), typeof(string), typeof(PrincipalInterestSplitBar), string.Empty,
            propertyChanged: (b, _, n) => ((PrincipalInterestSplitBar)b).InterestLabel.Text = n as string);

    /// <summary>Hide the two labels, for the thin per-row bars in the schedule.</summary>
    public static readonly BindableProperty ShowLabelsProperty =
        BindableProperty.Create(nameof(ShowLabels), typeof(bool), typeof(PrincipalInterestSplitBar), true,
            propertyChanged: (b, _, n) => ((PrincipalInterestSplitBar)b).LabelRow.IsVisible = (bool)n);

    /// <summary>Bar thickness; the corner radius follows so a thin bar stays a pill.</summary>
    public static readonly BindableProperty BarHeightProperty =
        BindableProperty.Create(nameof(BarHeight), typeof(double), typeof(PrincipalInterestSplitBar), 13.0,
            propertyChanged: (b, _, n) => ((PrincipalInterestSplitBar)b).ApplyHeight((double)n));

    public bool ShowLabels { get => (bool)GetValue(ShowLabelsProperty); set => SetValue(ShowLabelsProperty, value); }
    public double BarHeight { get => (double)GetValue(BarHeightProperty); set => SetValue(BarHeightProperty, value); }

    public double InterestShare { get => (double)GetValue(InterestShareProperty); set => SetValue(InterestShareProperty, value); }
    public string PrincipalText { get => (string)GetValue(PrincipalTextProperty); set => SetValue(PrincipalTextProperty, value); }
    public string InterestText { get => (string)GetValue(InterestTextProperty); set => SetValue(InterestTextProperty, value); }

    public PrincipalInterestSplitBar()
    {
        using (LoanCalculatorMaui.Extensions.PerfTrace.Measure("    ctl PrincipalInterestSplitBar.InitializeComponent")) InitializeComponent();
        ApplyShare();
    }

    private void ApplyHeight(double height)
    {
        BarFrame.HeightRequest = height;
        BarFrame.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(height / 2) };
    }

    private void ApplyShare()
    {
        var interest = Math.Clamp(double.IsNaN(InterestShare) ? 0 : InterestShare, 0, 1);
        PrincipalColumn.Width = new GridLength(1 - interest, GridUnitType.Star);
        InterestColumn.Width = new GridLength(interest, GridUnitType.Star);
    }
}
