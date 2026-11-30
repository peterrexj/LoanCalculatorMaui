namespace LoanCalculator.Core.Models
{
    /// <summary>
    /// Facts read off the yearly schedule for the page header. Pure, so it can be unit tested without a
    /// view model: both answers are "the first year where X", and an off-by-one in either would read as
    /// a plausible-looking wrong date.
    /// </summary>
    public static class AmortisationInsight
    {
        /// <summary>
        /// The first calendar year in which the remaining balance is at or below half the loan, or
        /// null when there is nothing to measure (no schedule, or a zero loan).
        /// </summary>
        public static int? HalfRepaidYear(IReadOnlyList<PaymentAmortisationOutput>? years, double loanAmount)
        {
            if (years is null || years.Count == 0 || loanAmount <= 0) return null;

            var half = loanAmount / 2;
            foreach (var y in years.OrderBy(t => t.YearOfPayment))
                if (y.BalanceAmount <= half) return y.YearOfPayment;

            return null;
        }

        /// <summary>
        /// The first calendar year in which more of the year's payments go to principal than to
        /// interest. For a long loan this is the point where the loan starts to "feel" like it is
        /// shrinking. Null when it never happens (a very short term at a high rate can start with
        /// principal ahead, which returns the first year) or there is no schedule.
        /// </summary>
        public static int? PrincipalOvertakesInterestYear(IReadOnlyList<PaymentAmortisationOutput>? years)
        {
            if (years is null || years.Count == 0) return null;

            foreach (var y in years.OrderBy(t => t.YearOfPayment))
                if (y.PrincipalAmount > y.InterestAmount) return y.YearOfPayment;

            return null;
        }
    }
}
