using LoanCalculator.Core.Helper;
using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.Income;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;

namespace LoanCalculator.UnitTests.Services;

[TestFixture]
public class SavedLoanTests
{
    private string _dir = null!;
    private string FilePath => Path.Combine(_dir, "savedloans.json");

    [SetUp] public void SetUp() { _dir = Path.Combine(Path.GetTempPath(), "savedloans-" + Guid.NewGuid()); Directory.CreateDirectory(_dir); }
    [TearDown] public void TearDown() { try { Directory.Delete(_dir, true); } catch { } }

    private static SavedLoan Loan(string name, double loan = 500_000, double rate = 6, int years = 30, int freq = 0) =>
        new() { Name = name, AssetPrice = 600_000, DepositAmount = 100_000, LoanAmount = loan, InterestRate = rate, TermInYears = years, FrequencyIndex = freq };

    [Test]
    public async Task RoundTrip_PreservesTheInputs()
    {
        var store = new SavedLoanStore(FilePath);
        var saved = Loan("Home");
        await store.UpsertAsync(saved);

        var back = (await new SavedLoanStore(FilePath).LoadAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(back.Id, Is.EqualTo(saved.Id));
            Assert.That(back.Name, Is.EqualTo("Home"));
            Assert.That(back.LoanAmount, Is.EqualTo(500_000));
            Assert.That(back.InterestRate, Is.EqualTo(6));
            Assert.That(back.TermInYears, Is.EqualTo(30));
        });
    }

    [Test]
    public async Task Upsert_WithSameId_ReplacesRatherThanDuplicates()
    {
        var store = new SavedLoanStore(FilePath);
        var a = Loan("A"); await store.UpsertAsync(a);
        a.Name = "A2"; await store.UpsertAsync(a);

        var all = await store.LoadAsync();
        Assert.That(all, Has.Count.EqualTo(1));
        Assert.That(all[0].Name, Is.EqualTo("A2"));
    }

    [Test]
    public async Task RenameAndDelete_Work()
    {
        var store = new SavedLoanStore(FilePath);
        var a = Loan("A"); var b = Loan("B");
        await store.UpsertAsync(a); await store.UpsertAsync(b);

        await store.RenameAsync(a.Id, "Renamed");
        await store.DeleteAsync(b.Id);

        var all = await store.LoadAsync();
        Assert.That(all.Select(l => l.Name), Is.EqualTo(new[] { "Renamed" }));
    }

    [Test]
    public async Task CorruptFile_ReadsAsEmpty_AndSelfHealsOnNextSave()
    {
        await File.WriteAllTextAsync(FilePath, "[{\"Name\":\"x\"}]}");
        var store = new SavedLoanStore(FilePath);

        Assert.That(await store.LoadAsync(), Is.Empty);

        await store.UpsertAsync(Loan("Fresh"));
        Assert.That((await store.LoadAsync()).Single().Name, Is.EqualTo("Fresh"));
    }

    [Test]
    public async Task ConcurrentSaves_NeverCorruptTheFile()
    {
        var store = new SavedLoanStore(FilePath);
        await Task.WhenAll(Enumerable.Range(0, 25).Select(i => store.UpsertAsync(Loan("L" + i))));

        Assert.That(await store.LoadAsync(), Has.Count.EqualTo(25));
    }

    [TestCase(0, false, true)]
    [TestCase(1, false, true)]
    [TestCase(2, false, false)]
    [TestCase(2, true, true)]
    [TestCase(50, true, true)]
    public void FreeLimit_IsTwo_PremiumIsUnlimited(int count, bool premium, bool allowed) =>
        Assert.That(SavedLoanStore.CanSaveAnother(count, premium), Is.EqualTo(allowed));

    [Test]
    public void DerivedFigures_AreRecalculatedFromTheInputs()
    {
        var l = Loan("x", loan: 400_000, rate: 5, years: 30);
        Assert.Multiple(() =>
        {
            Assert.That(l.PaymentPerPeriod, Is.EqualTo(2147.29).Within(0.5));
            Assert.That(l.TotalRepaid, Is.EqualTo(l.PaymentPerPeriod * 360).Within(1));
            Assert.That(l.InterestShare, Is.InRange(0.3, 0.6));
        });
    }

    // ── Applying to the live model ────────────────────────────────────────────

    private static LoanViewModel LiveLoan()
    {
        PageHelper.PageLoadingComplete();
        SharedServiceCore.LoadSafeOff();
        var vm = new LoanViewModel
        {
            HomeLoanInfo = new HomeLoanInformation
            {
                HomeLoanRepaymentRequest = new HomeLoanRepaymentInput { InterestRate = 5, LoanTermInYears = 20, TotalNumberPaymentPerYear = 12 },
                PropertyAmount = 300_000
            },
            TransactionRecords = new Incomes { IncomeExpenseEntries = [] }
        };
        vm.HomeLoanInfo.DepositAmountDirectInput = 50_000;
        vm.MarkInitializationComplete();
        return vm;
    }

    [Test]
    public void Apply_RestoresAllInputs()
    {
        var vm = LiveLoan();
        var saved = Loan("x", loan: 500_000, rate: 6.5, years: 25, freq: 1);

        Assert.That(SavedLoanMapper.Apply(vm, saved), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(vm.PropertyAmount, Is.EqualTo(600_000));
            Assert.That(vm.HomeLoanInfo.LoanAmount, Is.EqualTo(500_000).Within(1));
            Assert.That(vm.InterestRate, Is.EqualTo(6.5));
            Assert.That(vm.LoanTermInYears, Is.EqualTo(25));
            Assert.That(vm.RepaymentFrequencySelectedIndex, Is.EqualTo(1));
        });
    }

    [Test]
    public void Apply_WithUpfrontCosts_GrowsTheLoanSideNotTheDeposit()
    {
        var vm = LiveLoan();
        var saved = Loan("x", loan: 520_000);
        saved.UpfrontCosts = 20_000;   // total 620k, loan 520k → deposit 100k

        SavedLoanMapper.Apply(vm, saved);

        Assert.Multiple(() =>
        {
            Assert.That(vm.HomeLoanInfo.OtherExpenseTotalAmount, Is.EqualTo(20_000).Within(1));
            Assert.That(vm.HomeLoanInfo.LoanAmount, Is.EqualTo(520_000).Within(1));
            Assert.That(vm.HomeLoanInfo.PropertyTotalAmount - vm.HomeLoanInfo.LoanAmount, Is.EqualTo(100_000).Within(1),
                "the deposit must not absorb the upfront costs");
        });
    }

    [Test]
    public void CaptureThenApply_RoundTripsALiveLoan()
    {
        var src = LiveLoan();
        var saved = SavedLoanMapper.Capture(src, "Mine");

        var dst = LiveLoan();
        dst.PropertyAmount = 999_000;
        SavedLoanMapper.Apply(dst, saved);

        Assert.Multiple(() =>
        {
            Assert.That(dst.PropertyAmount, Is.EqualTo(src.PropertyAmount));
            Assert.That(dst.HomeLoanInfo.LoanAmount, Is.EqualTo(src.HomeLoanInfo.LoanAmount).Within(1));
            Assert.That(saved.DepositAmount, Is.EqualTo(50_000).Within(1));
        });
    }

    private static void AddRunning(LoanViewModel vm, string name, double amount)
    {
        vm.TransactionRecords!.Add(name, amount, LoanCalculator.Core.Models.Enums.TimeFrequencyEnum.Monthly, isCheckForExistingRequired: false);
    }

    [Test]
    public void Capture_KeepsTheItemisedRunningCosts_AndDropsZeroPlaceholders()
    {
        var vm = LiveLoan();
        AddRunning(vm, "Water bills", 0);
        AddRunning(vm, "Council bills", 150);
        AddRunning(vm, "Strata", 400);

        var saved = SavedLoanMapper.Capture(vm, "x");

        Assert.Multiple(() =>
        {
            Assert.That(saved.RunningCosts!.Select(c => c.Name), Is.EqualTo(new[] { "Council bills", "Strata" }));
            Assert.That(saved.RunningCostMonthly, Is.EqualTo(550).Within(0.01));
        });
    }

    [Test]
    public void Apply_ReplacesTheRunningCosts_ForEachLoanIndependently()
    {
        var vm = LiveLoan();
        AddRunning(vm, "Strata", 400);
        var flat = SavedLoanMapper.Capture(vm, "Flat");

        var house = LiveLoan();
        AddRunning(house, "Maintenance", 900);
        AddRunning(house, "Water bills", 60);
        var houseSaved = SavedLoanMapper.Capture(house, "House");

        SavedLoanMapper.Apply(vm, houseSaved);
        Assert.That(vm.TransactionRecords!.IncomeExpenseEntries!.Select(e => e.Name),
            Is.EqualTo(new[] { "Maintenance", "Water bills" }), "the flat's strata must not linger");

        SavedLoanMapper.Apply(vm, flat);
        Assert.That(vm.TransactionRecords.IncomeExpenseEntries!.Select(e => e.Name), Is.EqualTo(new[] { "Strata" }));
    }

    [Test]
    public void Apply_WithNullRunningCosts_LeavesTheCurrentOnesAlone()
    {
        var vm = LiveLoan();
        AddRunning(vm, "Strata", 400);
        var oldFormat = Loan("old");           // saved before running costs were captured → null
        Assert.That(oldFormat.RunningCosts, Is.Null);

        SavedLoanMapper.Apply(vm, oldFormat);

        Assert.That(vm.TransactionRecords!.IncomeExpenseEntries!.Select(e => e.Name), Is.EqualTo(new[] { "Strata" }));
    }

    [Test]
    public async Task RunningCosts_SurviveTheFileRoundTrip()
    {
        var l = Loan("x");
        l.RunningCosts = [new SavedRunningCost { Name = "Rates", Amount = 1_200, Frequency = LoanCalculator.Core.Models.Enums.TimeFrequencyEnum.Yearly }];
        var store = new SavedLoanStore(FilePath);
        await store.UpsertAsync(l);

        var back = (await new SavedLoanStore(FilePath).LoadAsync()).Single();

        Assert.Multiple(() =>
        {
            Assert.That(back.RunningCosts, Has.Count.EqualTo(1));
            Assert.That(back.RunningCosts![0].Frequency, Is.EqualTo(LoanCalculator.Core.Models.Enums.TimeFrequencyEnum.Yearly));
            Assert.That(back.RunningCostMonthly, Is.EqualTo(100).Within(0.01));
        });
    }
}
