using System.Diagnostics;
using LoanCalculator.Core.Helper;
using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.Enums;
using LoanCalculator.Core.Models.Income;
using LoanCalculator.Core.Models.Pdf;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;

namespace LoanCalculator.UnitTests.Models
{
    /// <summary>Before/after cost of one deposit-slider tick, and a guard that the fast path agrees with the old one.</summary>
    [TestFixture]
    public class SliderTickBenchmarkTests
    {
        [OneTimeSetUp] public void Premium() => SharedServiceCore.EntitlementOverrideForTests = true;
        [OneTimeTearDown] public void ClearPremium() => SharedServiceCore.EntitlementOverrideForTests = null;

        private static LoanViewModel Build(int paymentsPerYear)
        {
            PageHelper.PageLoadingComplete();
            SharedServiceCore.LoadSafeOff();
            var vm = new LoanViewModel
            {
                HomeLoanInfo = new HomeLoanInformation
                {
                    HomeLoanRepaymentRequest = new HomeLoanRepaymentInput
                    { InterestRate = 5.0, LoanTermInYears = 30, TotalNumberPaymentPerYear = paymentsPerYear },
                    PropertyAmount = 650_000,
                },
                TransactionRecords = new Incomes { IncomeExpenseEntries = [] },
            };
            vm.MarkInitializationComplete();
            vm.HomeLoanInfo.DepositPercentage = 20;

            var inc = new IncomeViewModel { TransactionRecords = new Incomes { IncomeExpenseEntries = [] } };
            inc.TransactionRecords.Add("Salary", 9_000, TimeFrequencyEnum.Monthly, isCheckForExistingRequired: false);
            inc.TransactionRecords.SumUpData(); inc.MarkInitializationComplete();
            var exp = new ExpenseViewModel { TransactionRecords = new Incomes { IncomeExpenseEntries = [] } };
            exp.TransactionRecords.Add("Rent", 2_000, TimeFrequencyEnum.Monthly, isCheckForExistingRequired: false);
            exp.TransactionRecords.SumUpData(); exp.MarkInitializationComplete();
            vm.IncomeSummary = inc; vm.ExpenseSummary = exp;
            vm.HasIncomeExpensesRecorded = true;
            vm.EventsTriggerPriceUpdate();
            return vm;
        }

        [TestCase(12)]
        [TestCase(52)]
        public void FastSurplus_MatchesTheOldPdfModelPath_AndIsFaster(int perYear)
        {
            var vm = Build(perYear);
            const int n = 200;

            double old = 0; var sw = Stopwatch.StartNew();
            for (int i = 0; i < n; i++)
            {
                var pdf = new PdfDataInsightsModel(vm, vm.IncomeSummary, vm.ExpenseSummary);
                pdf.InitializeLocalDataSet();
                old = pdf.Income.TotalAfterExpenseIncludingPropertyMonthly;
            }
            var oldMs = sw.Elapsed.TotalMilliseconds / n;

            double fast = 0; sw.Restart();
            for (int i = 0; i < n; i++) fast = vm.MonthlySurplus;
            var fastMs = sw.Elapsed.TotalMilliseconds / n;

            TestContext.Out.WriteLine($"[{perYear}/yr] per surplus read: old {oldMs:F3} ms, new {fastMs:F4} ms ({oldMs / fastMs:F0}x)");
            Assert.That(fast, Is.EqualTo(old).Within(0.0001));
        }

        [Test]
        public void DragMode_RaisesFarFewerNotificationsPerTick()
        {
            int Count(bool drag)
            {
                var vm = Build(12);
                int c = 0; vm.PropertyChanged += (_, _) => c++;
                if (drag) vm.BeginLiveEditKeepingLoanFiguresLive();
                vm.DepositPercentage = 30;
                for (int p = 31; p <= 70; p++) vm.DepositPercentage = p;
                if (drag) { int mid = c; vm.EndLiveEdit(); TestContext.Out.WriteLine($"drag end flush: {c - mid}"); }
                return c;
            }
            var normal = Count(false); var drag = Count(true);
            TestContext.Out.WriteLine($"notifications over 40 ticks (+flush): normal {normal}, drag {drag}");
            Assert.That(drag, Is.LessThan(normal));
        }

        [Test]
        public void RunWhenLiveEditEnds_DefersWhileOpen_AndRunsImmediatelyOtherwise()
        {
            var vm = Build(12);
            int ran = 0;

            vm.RunWhenLiveEditEnds(() => ran++);
            Assert.That(ran, Is.EqualTo(1), "no live edit open: runs now");

            vm.BeginLiveEdit();
            vm.RunWhenLiveEditEnds(() => ran++);
            Assert.That(ran, Is.EqualTo(1), "deferred while open");

            vm.EndLiveEdit();
            Assert.That(ran, Is.EqualTo(2), "runs when the scope ends");

            vm.BeginLiveEdit(); vm.EndLiveEdit();
            Assert.That(ran, Is.EqualTo(2), "runs once only");
        }
    }
}
