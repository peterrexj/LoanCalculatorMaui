namespace LoanCalculatorMaui.Controls;

/// <summary>A selectable chip. Selected = filled in the theme's input accent; unselected = outline only.</summary>
public partial class FrequencyChip : ContentView
{
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(FrequencyChip), string.Empty,
            propertyChanged: (b, _, n) => ((FrequencyChip)b).ChipLabel.Text = n as string);

    public static readonly BindableProperty IsSelectedProperty =
        BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(FrequencyChip), false,
            propertyChanged: (b, _, _) => ((FrequencyChip)b).ApplyState());

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }

    /// <summary>Position in the toggle, which is also the value of <c>RepaymentFrequencySelectedIndex</c>.</summary>
    public int Index { get; set; }

    public event EventHandler? Tapped;

    public FrequencyChip()
    {
        using (LoanCalculatorMaui.Extensions.PerfTrace.Measure("    ctl FrequencyChip.InitializeComponent")) InitializeComponent();
        ApplyState();
    }

    private void OnChipTapped(object? sender, TappedEventArgs e) => Tapped?.Invoke(this, EventArgs.Empty);

    private void ApplyState()
    {
        // Dynamic resources, so a theme change while the page is open still recolours the chip.
        if (IsSelected)
        {
            ChipFill.SetDynamicResource(BackgroundColorProperty, "LoanAppInputTextFgColor");
            ChipFill.Opacity = 1;
            ChipLabel.SetDynamicResource(Label.TextColorProperty, "LoanAppAppShellBgColor");
        }
        else
        {
            ChipFill.SetDynamicResource(BackgroundColorProperty, "LoanAppDefaultForegroundColor");
            ChipFill.Opacity = 0.14;
            ChipLabel.SetDynamicResource(Label.TextColorProperty, "LoanAppDefaultForegroundColor");
        }
    }
}
