using LoanCalculatorMaui.Extensions;

namespace LoanCalculatorMaui.View;

/// <summary>
/// Modal page listing the open source software and fonts the app ships, with their licence notices.
/// Handles every dismissal route (button, Android BACK, sheet swipe) so <see cref="Completion"/> always completes.
/// </summary>
public partial class LicencesPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _closing;

    public LicencesPage()
    {
        InitializeComponent();
        Build();
    }

    public Task<bool> Completion => _completion.Task;

    private void Build()
    {
        NoticeList.Add(Body(OpenSourceNotices.Intro, 0.8));

        foreach (var n in OpenSourceNotices.All)
        {
            var card = new VerticalStackLayout { Spacing = 2 };
            card.Add(Heading(n.Name));
            card.Add(Body($"{n.Licence}  ·  {n.Copyright}", 0.7));
            if (!string.IsNullOrEmpty(n.Url)) card.Add(Body(n.Url, 0.55));
            NoticeList.Add(card);
        }

        NoticeList.Add(Heading("MIT License"));
        NoticeList.Add(Body(OpenSourceNotices.MitText, 0.7));
        NoticeList.Add(Heading("SIL Open Font License 1.1"));
        NoticeList.Add(Body(OpenSourceNotices.OflSummary, 0.7));
        NoticeList.Add(Heading("Apache License 2.0"));
        NoticeList.Add(Body(OpenSourceNotices.ApacheSummary, 0.7));
    }

    private static Label Heading(string text)
    {
        var l = new Label { Text = text, FontAttributes = FontAttributes.Bold };
        l.SetDynamicResource(Label.FontSizeProperty, "FontSizeBody");
        l.SetDynamicResource(Label.FontFamilyProperty, "DefaultFontFamily");
        l.SetDynamicResource(Label.TextColorProperty, "LoanAppDefaultForegroundColor");
        return l;
    }

    private static Label Body(string text, double opacity)
    {
        var l = new Label { Text = text, Opacity = opacity };
        l.SetDynamicResource(Label.FontSizeProperty, "FontSizeSmall");
        l.SetDynamicResource(Label.FontFamilyProperty, "DefaultFontFamily");
        l.SetDynamicResource(Label.TextColorProperty, "LoanAppDefaultForegroundColor");
        return l;
    }

    private void OnClose(object? sender, EventArgs e) => _ = Dismiss();

    protected override bool OnBackButtonPressed()
    {
        _ = Dismiss();
        return true;
    }

    // iPad / Mac Catalyst sheet swipe dismisses without calling the button.
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _completion.TrySetResult(true);
    }

    private async Task Dismiss()
    {
        if (_closing) return;
        _closing = true;
        try { await Navigation.PopModalAsync(false); }
        catch { /* already gone */ }
        finally { _completion.TrySetResult(true); }
    }
}
