using System.Globalization;

namespace LoanCalculator.Core.Models
{
    public enum ComparisonWinner { Tie, A, B }

    /// <summary>One line of the details table. <see cref="Better"/> is Tie where neither side is "better" (e.g. term).</summary>
    public record ComparisonRow(string Label, string A, string B, ComparisonWinner Better);

    /// <summary>
    /// Pure comparison of two loans: a headline verdict first, then the detail rows. No view model
    /// is involved — both sides are <see cref="SavedLoan"/> snapshots — so comparing can never change
    /// the loan being edited on the Loan tab.
    /// </summary>
    public class LoanComparison
    {
        /// <summary>Differences smaller than this are treated as equal (rounding noise).</summary>
        private const double Epsilon = 0.5;

        public SavedLoan A { get; }
        public SavedLoan B { get; }
        public string Symbol { get; }

        public LoanComparison(SavedLoan a, SavedLoan b, string symbol = "$")
        {
            A = a; B = b; Symbol = symbol;
        }

        /// <summary>Payment normalised to a month so loans with different frequencies line up.</summary>
        public static double MonthlyEquivalent(SavedLoan l) => l.PaymentPerPeriod * l.PaymentsPerYear / 12.0;

        /// <summary>Positive when B costs less overall than A.</summary>
        public double TotalSavedByB => A.TotalRepaid - B.TotalRepaid;
        public double InterestSavedByB => A.TotalInterest - B.TotalInterest;
        public double MonthlySavedByB => MonthlyEquivalent(A) - MonthlyEquivalent(B);

        /// <summary>Loan payment (as a month) plus what the asset costs to keep: what leaves the account each month.</summary>
        public static double MonthlyOutgoing(SavedLoan l) => MonthlyEquivalent(l) + l.RunningCostMonthly;

        public bool IsComparable => A.LoanAmount > 0 && B.LoanAmount > 0 && A.TermInYears > 0 && B.TermInYears > 0;

        public ComparisonWinner CheaperOverall => IsComparable ? Pick(A.TotalRepaid, B.TotalRepaid, lowerWins: true) : ComparisonWinner.Tie;

        public string WinnerName => CheaperOverall switch { ComparisonWinner.A => A.Name, ComparisonWinner.B => B.Name, _ => string.Empty };

        /// <summary>"Home 6% costs $51,135 less overall" — the one sentence a user should leave with.</summary>
        public string Headline
        {
            get
            {
                if (!IsComparable) return "Add a loan amount and term to compare";
                if (CheaperOverall == ComparisonWinner.Tie) return "Both loans cost the same overall";
                var saved = Math.Abs(TotalSavedByB);
                return $"{WinnerName} costs {Money(saved)} less overall";
            }
        }

        /// <summary>The trade-off behind the headline: the cheaper loan is often the dearer one per month.</summary>
        public string SubHeadline
        {
            get
            {
                if (!IsComparable || CheaperOverall == ComparisonWinner.Tie) return string.Empty;

                var winner = CheaperOverall == ComparisonWinner.A ? A : B;
                var loser = CheaperOverall == ComparisonWinner.A ? B : A;
                var monthlyGap = MonthlyOutgoing(winner) - MonthlyOutgoing(loser);

                if (Math.Abs(monthlyGap) < Epsilon) return "Monthly cost is about the same.";
                // Payment averaged over a month, plus running costs: what actually leaves the account.
                return monthlyGap > 0
                    ? $"But the monthly cost is {Money(monthlyGap)} higher."
                    : $"And the monthly cost is {Money(-monthlyGap)} lower.";
            }
        }

        /// <summary>True when the plans repay at different frequencies, so their payments are not like for like.</summary>
        public bool FrequenciesDiffer => A.FrequencyIndex != B.FrequencyIndex;

        /// <summary>"$1,010 / fortnight" — the payment as the user will actually make it.</summary>
        public string PaymentLabel(SavedLoan l) => $"{Money(l.PaymentPerPeriod)} / {PeriodUnit(l)}";

        /// <summary>
        /// Purchase first (what you are buying and how it is funded), then the loan terms, then the
        /// cost. Purchase rows carry no "better" side: a bigger deposit or dearer asset is not a win.
        /// </summary>
        public IReadOnlyList<ComparisonRow> Rows
        {
            get
            {
                var rows = new List<ComparisonRow>
                {
                    new("Asset price", Money(A.AssetPrice), Money(B.AssetPrice), ComparisonWinner.Tie),
                    new("Upfront costs", Money(A.UpfrontCosts), Money(B.UpfrontCosts), ComparisonWinner.Tie),
                    new("Total asset cost", Money(A.TotalAssetCost), Money(B.TotalAssetCost), ComparisonWinner.Tie),
                    new("Deposit", Money(A.DepositAmount), Money(B.DepositAmount), ComparisonWinner.Tie),
                    new("Loan amount", Money(A.LoanAmount), Money(B.LoanAmount), Pick(A.LoanAmount, B.LoanAmount, true)),
                    new("Interest rate", Pct(A.InterestRate), Pct(B.InterestRate), Pick(A.InterestRate, B.InterestRate, true)),
                    new("Term", $"{A.TermInYears} yrs", $"{B.TermInYears} yrs", Pick(A.TermInYears, B.TermInYears, true)),
                };

                if (FrequenciesDiffer)
                {
                    // Real payments first and untinted (a weekly figure is smaller than a monthly one
                    // without being cheaper), then the monthly equivalent that CAN be compared.
                    rows.Add(new("Payment", PaymentLabel(A), PaymentLabel(B), ComparisonWinner.Tie));
                    rows.Add(new("≈ per month", Money(MonthlyEquivalent(A)), Money(MonthlyEquivalent(B)),
                        Pick(MonthlyEquivalent(A), MonthlyEquivalent(B), true)));
                }
                else
                {
                    rows.Add(new($"Payment ({Period(A)})", Money(A.PaymentPerPeriod), Money(B.PaymentPerPeriod),
                        Pick(A.PaymentPerPeriod, B.PaymentPerPeriod, true)));
                }

                // Running costs follow the asset, not the loan, so they sit beside the payment: together
                // they are what the user actually has to find every month.
                rows.Add(new("Running costs / month", Money(A.RunningCostMonthly), Money(B.RunningCostMonthly),
                    Pick(A.RunningCostMonthly, B.RunningCostMonthly, true)));
                rows.Add(new("Total monthly cost", Money(MonthlyOutgoing(A)), Money(MonthlyOutgoing(B)),
                    Pick(MonthlyOutgoing(A), MonthlyOutgoing(B), true)));
                rows.Add(new("Total repaid", Money(A.TotalRepaid), Money(B.TotalRepaid), Pick(A.TotalRepaid, B.TotalRepaid, true)));
                rows.Add(new("Total interest", Money(A.TotalInterest), Money(B.TotalInterest), Pick(A.TotalInterest, B.TotalInterest, true)));
                rows.Add(new("Interest share", $"{A.InterestShare:P0}", $"{B.InterestShare:P0}", Pick(A.InterestShare, B.InterestShare, true)));
                rows.Add(new("Paid off", $"{A.PaidOffOn:MMM yyyy}", $"{B.PaidOffOn:MMM yyyy}", Pick(A.TermInYears, B.TermInYears, true)));
                return rows;
            }
        }

        private static ComparisonWinner Pick(double a, double b, bool lowerWins)
        {
            if (Math.Abs(a - b) < Epsilon) return ComparisonWinner.Tie;
            return (a < b) == lowerWins ? ComparisonWinner.A : ComparisonWinner.B;
        }

        private string Money(double v) => $"{Symbol}{v.ToString("N0", CultureInfo.CurrentCulture)}";
        private static string Pct(double v) => $"{v:0.##}%";
        private static string PeriodUnit(SavedLoan l) => l.FrequencyIndex switch { 1 => "fortnight", 2 => "week", _ => "month" };
        private static string Period(SavedLoan l) => l.FrequencyIndex switch { 1 => "fortnightly", 2 => "weekly", _ => "monthly" };
    }
}
