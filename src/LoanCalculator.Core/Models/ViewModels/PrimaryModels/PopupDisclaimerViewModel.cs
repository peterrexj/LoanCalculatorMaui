using LoanCalculator.Core.Models.BaseExtensions;
using LoanCalculator.Core.Services;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Input;
#pragma warning disable SYSLIB1045

namespace LoanCalculator.Core.Models.ViewModels.PrimaryModels;

public class DisclaimerSection
{
    public string Text { get; set; } = string.Empty;
    public bool IsHeader { get; set; }
}

public class PopupDisclaimerViewModel : BaseViewModel
{
    [JsonIgnore]
    private readonly IErrorHandlingService _errorHandlingService;

    public ICommand PopupAcceptCommand { get; }
    public PopupDisclaimerViewModel(IErrorHandlingService errorHandlingService)
    {
        _errorHandlingService = errorHandlingService;
        PopupAcceptCommand = new Command(OnPopupAccept);
        IsActive = false;
    }

    private bool? _isPopupRequired;
    public bool IsPopupRequired
    {
        get
        {
            if (_isPopupRequired.HasValue == false)
            {
                if (SharedServiceCore.LocalStorage.IsInitialized)
                {
#if DEBUG
                    var started = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                    _isPopupRequired = SharedServiceCore.ShouldShowAppLaunchDisclaimer();
#if DEBUG
                    Console.WriteLine($"[PERF]     PopupDisclaimerViewModel.IsPopupRequired first read: {System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds:F0} ms");
#endif
                }
            }

            if (_isPopupRequired.HasValue == false)
            {
                return true;
            }

            return _isPopupRequired.Value;
        }
        set
        {
            _isPopupRequired = value;
            OnPropertyChanged(nameof(IsPopupRequired));
        }
    }

    private ObservableCollection<DisclaimerSection> _disclaimerSections = new();
    private bool _sectionsStale = true;

    /// <summary>
    /// Parsed on first read rather than at construction. The parse is a handful of regex passes over
    /// the whole disclaimer HTML — regex construction is slow on first use — and it used to run on
    /// every launch inside LoanView's constructor, for a popup that is only ever shown on first
    /// launch (or on an explicit reopen). Nothing reads this until the popup's content exists.
    /// </summary>
    public ObservableCollection<DisclaimerSection> DisclaimerSections
    {
        get
        {
            if (_sectionsStale)
            {
                _sectionsStale = false;
#if DEBUG
                var started = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
                _disclaimerSections = ParseHtmlSections(SharedServiceCore.DisclaimerData);
#if DEBUG
                Console.WriteLine($"[PERF]     PopupDisclaimerViewModel.DisclaimerSections parse: {System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds:F0} ms");
#endif
            }

            return _disclaimerSections;
        }
        set
        {
            _sectionsStale = false;
            _disclaimerSections = value;
            OnPropertyChanged(nameof(DisclaimerSections));
        }
    }

    /// <summary>Marks the sections for re-parsing on next read. Cheap: it does not parse.</summary>
    public void TriggerChange()
    {
        _sectionsStale = true;
    }

    // Shared HTML→sections parser. Used by the launch-consent popup and by the
    // Settings disclaimer/privacy popups, which now render these sections as native
    // text instead of hosting a WebView. (A WebView inside a full-screen SfPopup left
    // a native surface behind after the popup closed that blocked app navigation, and
    // it would not scroll on Android.)
    public static ObservableCollection<DisclaimerSection> ParseHtmlSections(string html)
    {
        var sections = new ObservableCollection<DisclaimerSection>();
        if (string.IsNullOrWhiteSpace(html))
            return sections;

        foreach (Match m in Regex.Matches(html, @"<h2[^>]*>(.*?)</h2>|<p[^>]*>(.*?)</p>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            string raw = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
            string text = Regex.Replace(raw, @"<[^>]+>", string.Empty).Trim();
            if (string.IsNullOrEmpty(text)) continue;
            sections.Add(new DisclaimerSection
            {
                Text = text,
                IsHeader = m.Groups[1].Success
            });
        }
        return sections;
    }

    private void OnPopupAccept()
    {
        SharedServiceCore.SetAppLaunchDisclaimerShown();
        IsPopupRequired = false;
    }
}