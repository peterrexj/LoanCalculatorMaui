using LoanCalculator.UITests.Infrastructure;

namespace LoanCalculator.UITests.Pages;

/// <summary>
/// The My loans page and the Compare page that opens on top of it. Both are modals reached from the
/// Loan tab's hero card.
/// </summary>
/// <remarks>
/// Saving asks for a name through a NATIVE prompt, and renaming/deleting confirm through native
/// dialogs, so those steps go through <see cref="AppDriver.EnterTextInPrompt"/> and
/// <see cref="AppDriver.AcceptDialog"/> rather than AutomationIds.
/// </remarks>
public sealed class SavedLoansPage(AppDriver app, LoanPage loan) : PageBase(app)
{
    public const string SaveButton = "SavedLoansSaveButton";
    public const string CompareButton = "SavedLoansCompareButton";
    public const string CloseButton = "SavedLoansCloseButton";
    public const string EmptyNote = "SavedLoansEmpty";

    public const string CompareVerdict = "CompareVerdict";
    public const string CompareHeadline = "CompareHeadline";
    public const string CompareDetails = "CompareDetails";
    public const string ComparePlanA = "ComparePlanA";
    public const string ComparePlanB = "ComparePlanB";
    public const string CompareClose = "CompareCloseButton";

    /// <summary>
    /// The key the app puts after <c>SavedLoanRow_</c> etc.: the name with everything that is not a
    /// letter or digit replaced by <c>_</c>. Mirrors <c>SavedLoansPage.RowKey</c> in the app.
    /// </summary>
    public static string Key(string name) => new(name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

    public static string Row(string name) => $"SavedLoanRow_{Key(name)}";
    public static string RenameChip(string name) => $"SavedLoanRename_{Key(name)}";
    public static string DeleteChip(string name) => $"SavedLoanDelete_{Key(name)}";

    // ── My loans ─────────────────────────────────────────────────────────────────

    public void Open()
    {
        loan.OpenAssetTab();
        App.ScrollTo(LoanPage.MyLoansLink);
        App.Tap(LoanPage.MyLoansLink);
        App.WaitUntilVisible(SaveButton, TimeSpan.FromSeconds(20));
    }

    public void Close()
    {
        App.Tap(CloseButton);
        App.WaitUntilGone(CloseButton, TimeSpan.FromSeconds(15));
    }

    public bool HasRow(string name, TimeSpan? timeout = null) => App.Exists(Row(name), timeout ?? TimeSpan.FromSeconds(3));

    /// <summary>Saves the loan currently on the Loan tab under <paramref name="name"/>. Page must be open.</summary>
    public void SaveCurrentAs(string name)
    {
        App.Tap(SaveButton);
        App.EnterTextInPrompt(name);
        App.AcceptDialog();
        App.WaitUntilVisible(Row(name), TimeSpan.FromSeconds(15));
    }

    /// <summary>Taps a row, which loads that loan and dismisses the page.</summary>
    public void Load(string name)
    {
        App.Tap(Row(name));
        App.WaitUntilGone(SaveButton, TimeSpan.FromSeconds(15));
    }

    public void Rename(string name, string newName)
    {
        App.Tap(RenameChip(name));
        App.EnterTextInPrompt(newName);
        App.AcceptDialog();
        App.WaitUntilVisible(Row(newName), TimeSpan.FromSeconds(15));
    }

    public void Delete(string name)
    {
        App.Tap(DeleteChip(name));
        App.AcceptDialog();
        App.WaitUntilGone(Row(name), TimeSpan.FromSeconds(15));
    }

    /// <summary>
    /// Deletes every saved loan. Names are unknown to the caller (an earlier run may have left
    /// some), so they are read back out of the page source — the same technique the store-capture
    /// fixture uses for the budget's seed rows. Page must be open.
    /// </summary>
    public void DeleteAll()
    {
        var keys = System.Text.RegularExpressions.Regex
            .Matches(App.PageSource, @"SavedLoanDelete_(\w+)")
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .ToList();

        foreach (var key in keys)
        {
            App.Tap($"SavedLoanDelete_{key}");
            App.AcceptDialog();
            App.WaitUntilGone($"SavedLoanDelete_{key}", TimeSpan.FromSeconds(15));
        }
    }

    // ── Compare ──────────────────────────────────────────────────────────────────

    /// <summary>Opens Compare from the My loans page. Needs at least one saved loan.</summary>
    public void OpenCompare()
    {
        App.Tap(CompareButton);
        App.WaitUntilVisible(CompareVerdict, TimeSpan.FromSeconds(20));
    }

    public void CloseCompare()
    {
        App.Tap(CompareClose);
        App.WaitUntilGone(CompareClose, TimeSpan.FromSeconds(15));
    }

    public string Headline() => App.Text(CompareHeadline);
}
