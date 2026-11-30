using LoanCalculator.UITests.Infrastructure;
using LoanCalculator.UITests.Pages;

namespace LoanCalculator.UITests.Tests;

/// <summary>
/// Saved loans and the Compare page. Both are modals opened from the "My loans" chip in the Loan
/// tab's hero card; Compare opens on top of My loans.
/// </summary>
/// <remarks>
/// <para>Every test starts from an empty list, and leaves one. Saved loans persist on the device, so
/// without that a name saved by one test (or by an earlier run) would still be there for the next.</para>
/// <para><b>Not covered here:</b> the free-tier limit of two. While <c>TESTING_PREMIUM_OVERRIDE</c> is on
/// every build counts as premium, so a third save succeeds and the limit can't be observed from the
/// UI. The rule itself is unit-tested (<c>SavedLoanTests.FreeLimit_IsTwo_PremiumIsUnlimited</c>);
/// add a UI case here once the override is removed.</para>
/// <para>Saving, renaming and deleting go through native dialogs, which are addressed by structure
/// (see <see cref="AppDriver.EnterTextInPrompt"/>) rather than by AutomationId.</para>
/// </remarks>
[TestFixture]
[Category("SavedLoans")]
public class SavedLoansTests : UITestBase
{
    [SetUp]
    public void StartWithNoSavedLoans()
    {
        TestData.EnsureLoan(Tabs, Loan);
        Tabs.GoTo(AppTab.Loan);
        SavedLoans.Open();
        SavedLoans.DeleteAll();
        SavedLoans.Close();
    }

    [TearDown]
    public void LeaveNoSavedLoansBehind()
    {
        try
        {
            ModalPages.DismissAny(App);
            Tabs.GoTo(AppTab.Loan);
            SavedLoans.Open();
            SavedLoans.DeleteAll();
            SavedLoans.Close();
        }
        catch (Exception)
        {
            // Cleanup only — the test's own result is what matters, and the next SetUp deletes anyway.
        }
    }

    [Test]
    public void TheMyLoansChipOpensTheSavedLoansPageAndCloseReturnsToTheLoanTab()
    {
        SavedLoans.Open();

        Assert.Multiple(() =>
        {
            Assert.That(App.Exists(SavedLoansPage.SaveButton), Is.True, "no 'Save current loan' button");
            Assert.That(App.Exists(SavedLoansPage.CompareButton), Is.True, "no 'Compare' chip");
            Assert.That(App.Exists(SavedLoansPage.EmptyNote), Is.True,
                "an empty list should say so rather than show a blank page");
        });

        SavedLoans.Close();
        Assert.That(App.Exists(LoanPage.SummaryBox, TimeSpan.FromSeconds(10)), Is.True,
            "closing My loans did not return to the Loan tab (the re-entry latch or the dismissal failed).");
    }

    [Test]
    public void ASavedLoanAppearsInTheListAndSurvivesARestart()
    {
        SavedLoans.Open();
        SavedLoans.SaveCurrentAs("Saved Home");
        SavedLoans.Close();

        App.RestartApp();
        Launch.WaitUntilReady();
        Tabs.GoTo(AppTab.Loan);
        SavedLoans.Open();

        Assert.That(SavedLoans.HasRow("Saved Home"), Is.True,
            "a loan saved before a relaunch was not in the list afterwards — it was not written to disk.");
    }

    /// <summary>
    /// The point of saving a loan: getting its inputs back. Rate is asserted because it is the one
    /// input that is both easy to change from the Loan tab and displayed as plain readable text.
    /// </summary>
    [Test]
    public void LoadingASavedLoanRestoresItsInterestRate()
    {
        Loan.SetInterestRate("4.5");
        SavedLoans.Open();
        SavedLoans.SaveCurrentAs("Rate Four Five");
        SavedLoans.Close();

        Loan.SetInterestRate("7.5");
        Assume.That(App.Text(LoanPage.InterestRateLabel), Does.Contain("7.5"), "could not move the rate away first");

        SavedLoans.Open();
        SavedLoans.Load("Rate Four Five");

        App.ScrollTo(LoanPage.InterestRateLabel);
        Assert.That(App.Text(LoanPage.InterestRateLabel), Does.Contain("4.5"),
            "loading a saved loan left the interest rate at the value it had before.");
    }

    [Test]
    public void RenamingASavedLoanReplacesItsRow()
    {
        SavedLoans.Open();
        SavedLoans.SaveCurrentAs("Old Name");

        SavedLoans.Rename("Old Name", "New Name");

        Assert.Multiple(() =>
        {
            Assert.That(SavedLoans.HasRow("New Name"), Is.True, "the renamed row is missing");
            Assert.That(SavedLoans.HasRow("Old Name", TimeSpan.FromSeconds(1)), Is.False, "the old name is still listed");
        });
    }

    [Test]
    public void DeletingASavedLoanRemovesItFromTheList()
    {
        SavedLoans.Open();
        SavedLoans.SaveCurrentAs("Doomed");

        SavedLoans.Delete("Doomed");

        Assert.That(SavedLoans.HasRow("Doomed", TimeSpan.FromSeconds(1)), Is.False);
        Assert.That(App.Exists(SavedLoansPage.EmptyNote), Is.True, "the empty-state note should return");
    }

    // ── Compare ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Plan A defaults to the loan on screen and Plan B to the newest saved one, so a 4.5% loan saved
    /// and then a 7.5% loan live must produce a headline naming the saved loan as the cheaper — a
    /// specific, falsifiable claim rather than just "something rendered".
    /// </summary>
    [Test]
    public void CompareNamesTheCheaperLoanInItsHeadline()
    {
        Loan.SetInterestRate("4.5");
        SavedLoans.Open();
        SavedLoans.SaveCurrentAs("Cheap Loan");
        SavedLoans.Close();

        Loan.SetInterestRate("7.5");
        SavedLoans.Open();
        SavedLoans.OpenCompare();

        var headline = SavedLoans.Headline();
        Assert.Multiple(() =>
        {
            Assert.That(headline, Does.StartWith("Cheap Loan costs"),
                $"the 4.5% loan should be named as cheaper than the live 7.5% loan. Headline: '{headline}'");
            Assert.That(headline, Does.EndWith("less overall"));
            Assert.That(App.Exists(SavedLoansPage.ComparePlanA), Is.True, "Plan A card missing");
            Assert.That(App.Exists(SavedLoansPage.ComparePlanB), Is.True, "Plan B card missing");
        });

        App.ScrollTo(SavedLoansPage.CompareDetails);
        Assert.That(App.Exists(SavedLoansPage.CompareDetails), Is.True, "the details table is missing");

        SavedLoans.CloseCompare();
        Assert.That(App.Exists(SavedLoansPage.SaveButton, TimeSpan.FromSeconds(10)), Is.True,
            "closing Compare should return to My loans, not skip past it.");
    }

    [Test]
    public void CompareWithNothingSavedExplainsWhatToDoInsteadOfOpeningEmpty()
    {
        SavedLoans.Open();
        App.Tap(SavedLoansPage.CompareButton);

        Assert.That(App.DialogIsOpen(), Is.True, "tapping Compare with no saved loans should explain why nothing opened");
        App.AcceptDialog();

        Assert.That(App.Exists(SavedLoansPage.CompareVerdict, TimeSpan.FromSeconds(2)), Is.False,
            "Compare opened with nothing to compare against.");
    }
}
