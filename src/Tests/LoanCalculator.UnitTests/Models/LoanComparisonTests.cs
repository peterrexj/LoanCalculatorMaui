using LoanCalculator.Core.Models;

namespace LoanCalculator.UnitTests.Models;

[TestFixture]
public class LoanComparisonTests
{
    private static SavedLoan L(string name, double loan, double rate, int years, int freq = 0) =>
        new() { Name = name, LoanAmount = loan, InterestRate = rate, TermInYears = years, FrequencyIndex = freq };

    [Test]
    public void LowerRate_WinsOverall_AndHeadlineNamesItWithTheSaving()
    {
        var c = new LoanComparison(L("High", 500_000, 7, 30), L("Low", 500_000, 6, 30));

        Assert.Multiple(() =>
        {
            Assert.That(c.CheaperOverall, Is.EqualTo(ComparisonWinner.B));
            Assert.That(c.TotalSavedByB, Is.GreaterThan(0));
            Assert.That(c.Headline, Does.StartWith("Low costs $").And.EndWith(" less overall"));
        });
    }

    [Test]
    public void SwappingTheSides_SwapsTheWinner()
    {
        var c = new LoanComparison(L("Low", 500_000, 6, 30), L("High", 500_000, 7, 30));
        Assert.Multiple(() =>
        {
            Assert.That(c.CheaperOverall, Is.EqualTo(ComparisonWinner.A));
            Assert.That(c.Headline, Does.StartWith("Low costs"));
        });
    }

    [Test]
    public void IdenticalLoans_AreATie()
    {
        var c = new LoanComparison(L("A", 400_000, 5, 25), L("B", 400_000, 5, 25));
        Assert.Multiple(() =>
        {
            Assert.That(c.CheaperOverall, Is.EqualTo(ComparisonWinner.Tie));
            Assert.That(c.Headline, Is.EqualTo("Both loans cost the same overall"));
            Assert.That(c.SubHeadline, Is.Empty);
        });
    }

    [Test]
    public void ShorterTerm_CostsLessOverall_ButMoreEachMonth_AndTheSubHeadlineSaysSo()
    {
        var c = new LoanComparison(L("Long", 400_000, 5, 30), L("Short", 400_000, 5, 15));

        Assert.Multiple(() =>
        {
            Assert.That(c.CheaperOverall, Is.EqualTo(ComparisonWinner.B));
            Assert.That(c.SubHeadline, Does.StartWith("But the monthly cost is").And.EndWith("higher."));
        });
    }

    [Test]
    public void FortnightlyVsMonthly_ShowsRealPaymentsUntinted_ThenAMonthlyEquivalentThatIsCompared()
    {
        var monthly = L("M", 400_000, 5, 30, 0);
        var fortnightly = L("F", 400_000, 5, 30, 1);
        var c = new LoanComparison(monthly, fortnightly);
        var rows = c.Rows.ToDictionary(r => r.Label);

        Assert.Multiple(() =>
        {
            Assert.That(c.FrequenciesDiffer, Is.True);
            Assert.That(LoanComparison.MonthlyEquivalent(fortnightly),
                Is.EqualTo(fortnightly.PaymentPerPeriod * 2).Within(0.01));
            Assert.That(rows["Payment"].B, Does.EndWith("/ fortnight"));
            Assert.That(rows["Payment"].A, Does.EndWith("/ month"));
            Assert.That(rows["Payment"].Better, Is.EqualTo(ComparisonWinner.Tie),
                "a fortnightly figure is smaller than a monthly one without being cheaper");
            Assert.That(rows.ContainsKey("≈ per month"), Is.True);
        });
    }

    [Test]
    public void SameFrequency_ShowsOneUnitPaymentRow()
    {
        var c = new LoanComparison(L("A", 400_000, 5, 30, 2), L("B", 400_000, 6, 30, 2));

        Assert.Multiple(() =>
        {
            Assert.That(c.FrequenciesDiffer, Is.False);
            Assert.That(c.Rows.Select(r => r.Label), Does.Contain("Payment (weekly)"));
            Assert.That(c.Rows.Select(r => r.Label), Does.Not.Contain("≈ per month"));
        });
    }

    [Test]
    public void PurchaseRows_ShowAssetUpfrontTotalAndDeposit_WithNoBetterSide()
    {
        var a = L("A", 500_000, 6, 30); a.AssetPrice = 600_000; a.UpfrontCosts = 20_000; a.DepositAmount = 120_000;
        var b = L("B", 450_000, 6, 30); b.AssetPrice = 580_000; b.UpfrontCosts = 10_000; b.DepositAmount = 140_000;
        var rows = new LoanComparison(a, b).Rows.ToDictionary(r => r.Label);

        Assert.Multiple(() =>
        {
            Assert.That(a.TotalAssetCost, Is.EqualTo(620_000));
            Assert.That(rows["Asset price"].A, Is.EqualTo("$600,000"));
            Assert.That(rows["Total asset cost"].B, Is.EqualTo("$590,000"));
            Assert.That(rows["Deposit"].B, Is.EqualTo("$140,000"));
            Assert.That(new[] { "Asset price", "Upfront costs", "Total asset cost", "Deposit" }
                .All(k => rows[k].Better == ComparisonWinner.Tie), Is.True);
        });
    }

    [Test]
    public void Rows_MarkTheBetterSide_AndLeaveEqualRowsAsTie()
    {
        var c = new LoanComparison(L("A", 500_000, 7, 30), L("B", 500_000, 6, 30));
        var rows = c.Rows.ToDictionary(r => r.Label);

        Assert.Multiple(() =>
        {
            Assert.That(rows["Interest rate"].Better, Is.EqualTo(ComparisonWinner.B));
            Assert.That(rows["Total repaid"].Better, Is.EqualTo(ComparisonWinner.B));
            Assert.That(rows["Term"].Better, Is.EqualTo(ComparisonWinner.Tie));
            Assert.That(rows["Loan amount"].Better, Is.EqualTo(ComparisonWinner.Tie));
        });
    }

    [Test]
    public void EmptyLoan_IsNotComparable_AndDoesNotThrow()
    {
        var c = new LoanComparison(L("A", 0, 5, 30), L("B", 400_000, 5, 30));
        Assert.Multiple(() =>
        {
            Assert.That(c.IsComparable, Is.False);
            Assert.That(c.Headline, Does.Contain("Add a loan amount"));
            Assert.DoesNotThrow(() => _ = c.Rows);
        });
    }

    [Test]
    public void CurrencySymbol_IsUsedInTheHeadline()
    {
        var c = new LoanComparison(L("A", 500_000, 7, 30), L("B", 500_000, 6, 30), "£");
        Assert.That(c.Headline, Does.Contain("£"));
    }

    [Test]
    public void RunningCosts_CanTipTheMonthlyCost_AndAppearInTheRows()
    {
        var cheapLoan = L("CheapLoan", 400_000, 5, 30);
        cheapLoan.RunningCosts = [new SavedRunningCost { Name = "Strata", Amount = 1_000 }];
        var dearLoan = L("DearLoan", 400_000, 5.2, 30);
        dearLoan.RunningCosts = [];

        var c = new LoanComparison(cheapLoan, dearLoan);
        var rows = c.Rows.ToDictionary(r => r.Label);

        Assert.Multiple(() =>
        {
            Assert.That(cheapLoan.RunningCostMonthly, Is.EqualTo(1_000));
            Assert.That(rows["Running costs / month"].Better, Is.EqualTo(ComparisonWinner.B));
            Assert.That(rows["Total monthly cost"].Better, Is.EqualTo(ComparisonWinner.B),
                "the loan with the lower payment is dearer once running costs are counted");
            Assert.That(c.CheaperOverall, Is.EqualTo(ComparisonWinner.A));
            Assert.That(c.SubHeadline, Does.StartWith("But the monthly cost is").And.EndWith("higher."));
        });
    }

    [Test]
    public void RunningCosts_ConvertEachItemToAMonth()
    {
        var l = L("x", 400_000, 5, 30);
        l.RunningCosts =
        [
            new SavedRunningCost { Name = "Water", Amount = 100, Frequency = LoanCalculator.Core.Models.Enums.TimeFrequencyEnum.Monthly },
            new SavedRunningCost { Name = "Rates", Amount = 1_200, Frequency = LoanCalculator.Core.Models.Enums.TimeFrequencyEnum.Yearly },
        ];
        Assert.That(l.RunningCostMonthly, Is.EqualTo(200).Within(0.01));
    }

    [Test]
    public void LoanSavedBeforeRunningCostsExisted_HasNone_AndDoesNotThrow()
    {
        var l = L("old", 400_000, 5, 30);   // RunningCosts stays null
        Assert.Multiple(() =>
        {
            Assert.That(l.RunningCosts, Is.Null);
            Assert.That(l.RunningCostMonthly, Is.EqualTo(0));
            Assert.DoesNotThrow(() => _ = new LoanComparison(l, l).Rows);
        });
    }
}
