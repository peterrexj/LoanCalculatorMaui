using LoanCalculator.Core.Models.Enums;

namespace LoanCalculator.Core.Models
{
    /// <summary>One itemised running cost (rates, strata, insurance…) as the user entered it.</summary>
    public class SavedRunningCost
    {
        public string Name { get; set; } = string.Empty;
        public double Amount { get; set; }
        public TimeFrequencyEnum Frequency { get; set; } = TimeFrequencyEnum.Monthly;

        public double Monthly => ModelHelper.ConvertAmountToMonthlyFrequency(Amount, Frequency);
    }

    /// <summary>
    /// The inputs of one loan, saved by name. Inputs only — income and expenses are deliberately not
    /// part of it — and no derived figures: payment, total repaid and paid-off date are recalculated
    /// from these, so a later change to the calculation can never leave a saved loan showing stale
    /// numbers.
    /// </summary>
    public class SavedLoan
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public DateTime SavedOn { get; set; } = DateTime.Now;

        /// <summary>Asset price, excluding upfront costs.</summary>
        public double AssetPrice { get; set; }

        /// <summary>Upfront costs folded into the loan (stamp duty, fees…).</summary>
        public double UpfrontCosts { get; set; }

        public double DepositAmount { get; set; }

        /// <summary>Asset price plus the upfront costs folded into the loan.</summary>
        public double TotalAssetCost => AssetPrice + UpfrontCosts;
        public double LoanAmount { get; set; }

        /// <summary>
        /// What it costs to keep the asset, itemised. Belongs to the loan because it belongs to the
        /// asset: two properties have different rates, strata and upkeep. <c>null</c> means "not
        /// captured" (a loan saved before this existed) and loading it leaves the current running
        /// costs alone; an empty list means "none", and loading it clears them.
        /// </summary>
        public List<SavedRunningCost>? RunningCosts { get; set; }

        public double RunningCostMonthly => RunningCosts?.Sum(c => c.Monthly) ?? 0;

        public double InterestRate { get; set; }
        public int TermInYears { get; set; }

        /// <summary>0 monthly, 1 fortnightly, 2 weekly — same as <c>RepaymentFrequencySelectedIndex</c>.</summary>
        public int FrequencyIndex { get; set; }

        public int PaymentsPerYear => FrequencyIndex switch { 1 => 24, 2 => 52, _ => 12 };

        /// <summary>Payment per period, recalculated from the inputs.</summary>
        public double PaymentPerPeriod => Repayment()?.TermPayment ?? 0;

        public double TotalRepaid => Repayment()?.TotalPayment ?? 0;
        public double TotalInterest => Repayment()?.TotalInterestPayment ?? 0;

        /// <summary>Share of everything repaid that is interest, 0–1.</summary>
        public double InterestShare => TotalRepaid > 0 ? TotalInterest / TotalRepaid : 0;

        /// <summary>Month the last payment falls, if the first is made this month.</summary>
        public DateTime PaidOffOn => DateTime.Today.AddMonths(Math.Max(TermInYears * 12 - 1, 0));

        private PaymentOutput? Repayment() =>
            LoanAmount <= 0 || TermInYears <= 0
                ? null
                : HomeLoanCalculator.CalculateHomeLoan(LoanAmount, new HomeLoanRepaymentInput
                {
                    InterestRate = InterestRate,
                    LoanTermInYears = TermInYears,
                    TotalNumberPaymentPerYear = PaymentsPerYear,
                });
    }
}
