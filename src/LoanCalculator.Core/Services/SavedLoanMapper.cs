using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.Income;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;

namespace LoanCalculator.Core.Services
{
    /// <summary>Moves a loan between the live <see cref="LoanViewModel"/> and a <see cref="SavedLoan"/>.</summary>
    public static class SavedLoanMapper
    {
        public static SavedLoan Capture(LoanViewModel vm, string name, Guid? id = null)
        {
            var info = vm.HomeLoanInfo;
            var total = info?.PropertyTotalAmount ?? 0;
            var loan = info?.LoanAmount ?? 0;

            return new SavedLoan
            {
                Id = id ?? Guid.NewGuid(),
                Name = name,
                SavedOn = DateTime.Now,
                AssetPrice = vm.PropertyAmount,
                UpfrontCosts = info?.OtherExpenseTotalAmount ?? 0,
                LoanAmount = loan,
                DepositAmount = Math.Max(total - loan, 0),
                InterestRate = vm.InterestRate,
                TermInYears = vm.LoanTermInYears,
                FrequencyIndex = vm.RepaymentFrequencySelectedIndex,
                RunningCosts = vm.TransactionRecords?.IncomeExpenseEntries?
                    .Where(e => e.Amount > 0)   // the zero-valued defaults (water, gas…) are placeholders
                    .Select(e => new SavedRunningCost { Name = e.Name, Amount = e.Amount, Frequency = e.Frequency })
                    .ToList() ?? new List<SavedRunningCost>(),
            };
        }

        /// <summary>
        /// Writes a saved loan into the live model. The order is load-bearing — see
        /// <c>WizardViewModel.Commit()</c>: the model stores a total plus ONE split point, every
        /// amount setter rewrites both sides, so costs go first, then the asset, and exactly one
        /// side of the deposit/loan split last. The loan is written (the deposit is derived from it),
        /// so a loan whose costs exceed the deposit can never be credited to the user's savings.
        /// </summary>
        public static bool Apply(LoanViewModel vm, SavedLoan saved)
        {
            if (!vm.HasInitialized || vm.HomeLoanInfo == null) return false;

            vm.BeginLiveEdit();
            try
            {
                vm.InterestRate = saved.InterestRate;
                vm.LoanTermInYears = saved.TermInYears;
                vm.RepaymentFrequencySelectedIndex = saved.FrequencyIndex;

                // Upfront costs live in several itemised buckets; only "Other" is set here, so aim it
                // at whatever brings the total to the saved figure.
                var others = vm.HomeLoanInfo.OtherExpenseTotalAmount - vm.OtherExpenses;
                vm.OtherExpenses = Math.Max(saved.UpfrontCosts - others, 0);

                ApplyRunningCosts(vm, saved);

                vm.PropertyAmount = saved.AssetPrice;
                vm.LoanAmountDirectInput = saved.LoanAmount;
            }
            finally
            {
                vm.EndLiveEdit();
            }
            return true;
        }

        /// <summary>Replaces the loan's running costs with the saved list; <c>null</c> leaves them alone.</summary>
        private static void ApplyRunningCosts(LoanViewModel vm, SavedLoan saved)
        {
            if (saved.RunningCosts == null) return;

            vm.TransactionRecords ??= new Incomes { IncomeExpenseEntries = [] };
            vm.TransactionRecords.DeleteAll();
            foreach (var cost in saved.RunningCosts)
                vm.TransactionRecords.Add(cost.Name, cost.Amount, cost.Frequency, isCheckForExistingRequired: false);

            vm.TransactionRecords.SumUpData();
            vm.RefreshExpenseTabPropertyChanged();
        }
    }
}
