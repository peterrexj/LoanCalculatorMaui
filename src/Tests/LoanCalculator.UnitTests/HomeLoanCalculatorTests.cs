using LoanCalculator.Core;
using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.Income.Summary;

namespace LoanCalculator.UnitTests
{
    [TestFixture]
    public class HomeLoanCalculatorTests
    {
        private static HomeLoanRepaymentInput MakeInput(double interestRate, int termYears, int paymentsPerYear) =>
            new HomeLoanRepaymentInput
            {
                InterestRate = interestRate,
                LoanTermInYears = termYears,
                TotalNumberPaymentPerYear = paymentsPerYear
            };

        // ── CalculateHomeLoan ────────────────────────────────────────────────

        [Test]
        public void CalculateHomeLoan_InvalidPrincipal_ReturnsEmptyOutput()
        {
            var result = HomeLoanCalculator.CalculateHomeLoan(0, MakeInput(5, 30, 12));
            Assert.That(result, Is.Not.Null);
            Assert.That(result.TermPayment, Is.EqualTo(0));
        }

        [Test]
        public void CalculateHomeLoan_NegativePrincipal_ReturnsEmptyOutput()
        {
            var result = HomeLoanCalculator.CalculateHomeLoan(-100000, MakeInput(5, 30, 12));
            Assert.That(result.TermPayment, Is.EqualTo(0));
        }

        [Test]
        public void CalculateHomeLoan_ZeroPaymentsPerYear_ReturnsEmptyOutput()
        {
            var result = HomeLoanCalculator.CalculateHomeLoan(500000, MakeInput(5, 30, 0));
            Assert.That(result.TermPayment, Is.EqualTo(0));
        }

        [Test]
        public void CalculateHomeLoan_ZeroTermYears_ReturnsEmptyOutput()
        {
            var result = HomeLoanCalculator.CalculateHomeLoan(500000, MakeInput(5, 0, 12));
            Assert.That(result.TermPayment, Is.EqualTo(0));
        }

        [Test]
        public void CalculateHomeLoan_ZeroInterestRate_DividesEvenlyAcrossTerms()
        {
            double principal = 360000;
            var input = MakeInput(0, 30, 12); // 360 monthly payments

            var result = HomeLoanCalculator.CalculateHomeLoan(principal, input);

            Assert.That(result, Is.Not.Null);
            Assert.That(result.InterestRatePercentage, Is.EqualTo(0));
            Assert.That(result.TermInterestRate, Is.EqualTo(0));
            Assert.That(result.TermPayment, Is.EqualTo(1000).Within(0.01));
            Assert.That(result.TotalPayment, Is.EqualTo(principal).Within(0.01));
            Assert.That(result.TotalInterestPayment, Is.EqualTo(0).Within(0.01));
        }

        [Test]
        public void CalculateHomeLoan_StandardMonthly_MatchesPMTFormula()
        {
            // Standard 30-year mortgage at 6% monthly: PMT ≈ $2,997.75
            double principal = 500000;
            var input = MakeInput(6, 30, 12);

            var result = HomeLoanCalculator.CalculateHomeLoan(principal, input);

            Assert.That(result.TermPayment, Is.EqualTo(2997.75).Within(0.50));
            Assert.That(result.TotalPayment, Is.GreaterThan(principal));
            Assert.That(result.TotalInterestPayment, Is.GreaterThan(0));
            Assert.That(result.TotalNumberPaymentPerYear, Is.EqualTo(12));
        }

        [Test]
        public void CalculateHomeLoan_FortnightlyPayments_LowerTermPaymentThanMonthly()
        {
            double principal = 500000;
            var monthly = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(6, 30, 12));
            var fortnightly = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(6, 30, 26));

            // Fortnightly payment is lower per-term than monthly (26 payments vs 12 per year)
            Assert.That(fortnightly.TermPayment, Is.LessThan(monthly.TermPayment));
            // Rough check: fortnightly ≈ monthly * 12/26
            Assert.That(fortnightly.TermPayment, Is.EqualTo(monthly.TermPayment * 12.0 / 26).Within(200));
        }

        [Test]
        public void CalculateHomeLoan_WeeklyPayments_LowerTotalInterestThanMonthly()
        {
            double principal = 500000;
            var monthly = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(6, 30, 12));
            var weekly = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(6, 30, 52));

            Assert.That(weekly.TotalInterestPayment, Is.LessThan(monthly.TotalInterestPayment));
        }

        [Test]
        public void CalculateHomeLoan_HigherInterestRate_IncreasesTermPayment()
        {
            double principal = 400000;
            var low = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(3, 25, 12));
            var high = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(8, 25, 12));

            Assert.That(high.TermPayment, Is.GreaterThan(low.TermPayment));
            Assert.That(high.TotalInterestPayment, Is.GreaterThan(low.TotalInterestPayment));
        }

        [Test]
        public void CalculateHomeLoan_ShorterTerm_IncreasesTermPayment()
        {
            double principal = 400000;
            var long30 = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(5, 30, 12));
            var short15 = HomeLoanCalculator.CalculateHomeLoan(principal, MakeInput(5, 15, 12));

            Assert.That(short15.TermPayment, Is.GreaterThan(long30.TermPayment));
            Assert.That(short15.TotalInterestPayment, Is.LessThan(long30.TotalInterestPayment));
        }

        [Test]
        public void CalculateHomeLoan_InterestRatePercentageIsRateOver100()
        {
            var result = HomeLoanCalculator.CalculateHomeLoan(300000, MakeInput(6, 30, 12));
            Assert.That(result.InterestRatePercentage, Is.EqualTo(0.06).Within(0.0001));
        }

        [Test]
        public void CalculateHomeLoan_TermInterestRateIsAnnualRateDividedByPaymentsPerYear()
        {
            var result = HomeLoanCalculator.CalculateHomeLoan(300000, MakeInput(6, 30, 12));
            Assert.That(result.TermInterestRate, Is.EqualTo(0.06 / 12).Within(0.000001));
        }

        // ── CalculateHomeLoanPayments / BuildPaymentSchedule ─────────────────
        //
        // The per-payment schedule is no longer produced by CalculateHomeLoanPayments. It was
        // building one object per payment across the whole term — 1,560 of them for a weekly
        // 30-year loan — on a path that runs for every keystroke and every pixel of the deposit
        // slider, and then discarding them unread. These tests ask for it explicitly, which is
        // exactly what the amortisation builders now do.

        /// <summary>Building the figures must NOT build the schedule — that is the whole point.</summary>
        [Test]
        public void CalculateHomeLoanPayments_DoesNotBuildTheSchedule()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(300000, MakeInput(5, 30, 52));

            Assert.Multiple(() =>
            {
                Assert.That(summary.PaymentTerms, Is.Empty,
                    "the schedule was built on a path that discards it 99% of the time");
                Assert.That(summary.Payment!.TermPayment, Is.GreaterThan(0),
                    "the figures a caller actually wanted must still be there");
                Assert.That(summary.ScheduleTotalPayments, Is.EqualTo(30 * 52),
                    "the inputs needed to build the schedule later must be kept");
            });
        }

        [Test]
        public void BuildPaymentSchedule_IsIdempotent()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(300000, MakeInput(5, 25, 12));

            HomeLoanCalculator.BuildPaymentSchedule(summary);
            var afterFirst = summary.PaymentTerms!.Count;
            HomeLoanCalculator.BuildPaymentSchedule(summary);

            Assert.That(summary.PaymentTerms!.Count, Is.EqualTo(afterFirst),
                "a second call must not append a second schedule");
        }

        /// <summary>The amortisation builder is the real consumer, and builds it itself.</summary>
        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_BuildsTheScheduleItself()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(300000, MakeInput(5, 25, 12));
            Assume.That(summary.PaymentTerms, Is.Empty);

            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            Assert.That(summary.PaymentTerms, Is.Not.Empty,
                "callers pass only a summary, so the builder has to produce the schedule it needs");
        }

        [Test]
        public void CalculateHomeLoanPayments_TermCountMatchesLoanTerm()
        {
            var input = MakeInput(5, 25, 12);
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(300000, input);
            HomeLoanCalculator.BuildPaymentSchedule(summary);

            Assert.That(summary.PaymentTerms.Count, Is.EqualTo(25 * 12));
        }

        [Test]
        public void CalculateHomeLoanPayments_FirstPayment_HasCorrectStructure()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(300000, MakeInput(6, 30, 12));
            HomeLoanCalculator.BuildPaymentSchedule(summary);

            var first = summary.PaymentTerms[0];
            Assert.That(first.TermNumber, Is.EqualTo(1));
            Assert.That(first.InterestAmount, Is.GreaterThan(0));
            Assert.That(first.PrincipalAmount, Is.GreaterThan(0));
            Assert.That(first.InterestAmount + first.PrincipalAmount,
                Is.EqualTo(first.PaymentAmount).Within(0.01));
        }

        [Test]
        public void CalculateHomeLoanPayments_InterestDecreasesPrincipalIncreasesOverTime()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(400000, MakeInput(5, 30, 12));
            HomeLoanCalculator.BuildPaymentSchedule(summary);

            var first = summary.PaymentTerms[0];
            var last = summary.PaymentTerms[^1];

            Assert.That(last.InterestAmount, Is.LessThan(first.InterestAmount));
            Assert.That(last.PrincipalAmount, Is.GreaterThan(first.PrincipalAmount));
        }

        [Test]
        public void CalculateHomeLoanPayments_AllPaymentAmountsAreEqual()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(300000, MakeInput(5, 20, 12));
            HomeLoanCalculator.BuildPaymentSchedule(summary);
            var firstPayment = summary.PaymentTerms[0].PaymentAmount;

            Assert.That(summary.PaymentTerms.All(t => Math.Abs(t.PaymentAmount - firstPayment) < 0.01), Is.True);
        }

        [Test]
        public void CalculateHomeLoanPayments_ZeroInterest_AllPrincipalNoInterest()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(120000, MakeInput(0, 10, 12));
            HomeLoanCalculator.BuildPaymentSchedule(summary);

            // Not.Empty first: All() on an empty list is vacuously true, so without this these two
            // assertions would pass against a schedule that was never built.
            Assert.That(summary.PaymentTerms, Is.Not.Empty);
            Assert.That(summary.PaymentTerms.All(t => t.InterestAmount == 0), Is.True);
            Assert.That(summary.PaymentTerms.All(t => t.PrincipalAmount > 0), Is.True);
        }

        // ── UpdateLoanPaymentAmortizationDataByYear ──────────────────────────

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_NullSummary_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
                HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(null));
        }

        private static readonly DateTime November2026 = new(2026, 11, 14);

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_StartsInTheCurrentYearWithTheRemainingMonths()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(400000, MakeInput(5, 30, 12));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            var terms = summary.PaymentAmortizationTerms!;
            var first = terms[0];

            // Nov + Dec 2026 = 2 payments; 2026..2056 = 31 calendar years, the last holding 10 (Jan-Oct)
            Assert.Multiple(() =>
            {
                Assert.That(terms.Count, Is.EqualTo(31));
                Assert.That(first.YearOfPayment, Is.EqualTo(2026));
                Assert.That(first.PaymentAmount, Is.EqualTo(2 * summary.Payment!.TermPayment).Within(0.01));
                Assert.That(first.PrincipalAmount, Is.GreaterThan(0), "the current year must not be empty");
                Assert.That(terms[1].PaymentAmount, Is.EqualTo(12 * summary.Payment.TermPayment).Within(0.01));
                Assert.That(terms.Last().YearOfPayment, Is.EqualTo(2056));
                Assert.That(terms.Last().PaymentAmount, Is.EqualTo(10 * summary.Payment.TermPayment).Within(0.01));
            });
        }

        [TestCase(12)]
        [TestCase(24)]
        [TestCase(52)]
        public void UpdateLoanPaymentAmortizationDataByYear_EveryPaymentIsAccountedForOnce(int perYear)
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(400000, MakeInput(5, 20, perYear));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            var terms = summary.PaymentAmortizationTerms!;
            Assert.Multiple(() =>
            {
                Assert.That(terms.Sum(t => t.PaymentAmount),
                    Is.EqualTo(summary.PaymentTerms!.Sum(t => t.PaymentAmount)).Within(0.01));
                Assert.That(terms.Sum(t => t.PrincipalAmount), Is.EqualTo(400000).Within(1.0));
                Assert.That(terms.Select(t => t.YearOfPayment), Is.Ordered.And.Unique);
                Assert.That(terms[0].YearOfPayment, Is.EqualTo(2026));
            });
        }

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_LastEntryHasZeroBalance()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(400000, MakeInput(5, 30, 12));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            Assert.That(summary.PaymentAmortizationTerms.Last().BalanceAmount, Is.EqualTo(0));
        }

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_BalanceMonotonicallyDecreases()
        {
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(500000, MakeInput(6, 25, 12));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            var balances = summary.PaymentAmortizationTerms.Select(t => t.BalanceAmount).ToList();
            for (int i = 1; i < balances.Count; i++)
                Assert.That(balances[i], Is.LessThan(balances[i - 1]),
                    $"Balance at year {i} ({balances[i]:F2}) should be less than year {i - 1} ({balances[i - 1]:F2})");
        }

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_BalanceNeverExceedsPrincipal()
        {
            double principal = 300000;
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(principal, MakeInput(7, 20, 12));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            foreach (var term in summary.PaymentAmortizationTerms)
                Assert.That(term.BalanceAmount, Is.LessThanOrEqualTo(principal + 1.0),
                    $"Balance {term.BalanceAmount:F2} at term {term.TermNumber} exceeds principal {principal}");
        }

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_MidpointBalanceIsRoughlyHalfPrincipal()
        {
            // For a 20-year loan, at year 10 the outstanding balance is still well above half the
            // principal (because early payments are mostly interest). It should be between 50%–80%.
            double principal = 400000;
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(principal, MakeInput(5, 20, 12));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            // index 0 = rest of 2026, index 10 = end of 2036 (~10 years in)
            double midBalance = summary.PaymentAmortizationTerms[10].BalanceAmount;
            Assert.That(midBalance, Is.GreaterThan(principal * 0.40),
                "Midpoint balance should be well above 40% of principal");
            Assert.That(midBalance, Is.LessThan(principal * 0.90),
                "Midpoint balance should be below 90% of principal");
        }

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_ZeroInterest_BalanceDecreasesByEqualAmountsEachYear()
        {
            double principal = 240000;
            var summary = HomeLoanCalculator.CalculateHomeLoanPayments(principal, MakeInput(0, 20, 12));
            HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary, November2026);

            // With zero interest every full year reduces the balance by the same amount. The first
            // and last years are partial, so only the whole years in between are compared.
            double expectedAnnualReduction = principal / 20;
            var terms = summary.PaymentAmortizationTerms!;
            for (int i = 2; i < terms.Count - 1; i++)
            {
                double reduction = terms[i - 1].BalanceAmount - terms[i].BalanceAmount;
                Assert.That(reduction, Is.EqualTo(expectedAnnualReduction).Within(1.0),
                    $"Year {terms[i].YearOfPayment} reduction {reduction:F2} should equal {expectedAnnualReduction:F2}");
            }
        }

        // ── UpdateExpenseProjectionDataByYear ────────────────────────────────

        [Test]
        public void UpdateExpenseProjectionDataByYear_CreatesCorrectNumberOfTerms()
        {
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = 50000,
                AnnualGrowthRate = 3,
                NumberOfYearsProjection = 5
            };

            HomeLoanCalculator.UpdateExpenseProjectionDataByYear(summary, 0);

            // Year 0 + 4 growth years = 5 entries (loop is year=1..N-1, so N-1 growth years + the initial)
            Assert.That(summary.ProjectionTerms.Count, Is.EqualTo(5));
        }

        [Test]
        public void UpdateExpenseProjectionDataByYear_FirstTermHasZeroGrowth()
        {
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = 60000,
                AnnualGrowthRate = 5,
                NumberOfYearsProjection = 3
            };

            HomeLoanCalculator.UpdateExpenseProjectionDataByYear(summary, 0);

            var first = summary.ProjectionTerms[0];
            Assert.That(first.GrowthPercentage, Is.EqualTo(0));
            Assert.That(first.TermGrowthAmount, Is.EqualTo(0));
        }

        [Test]
        public void UpdateExpenseProjectionDataByYear_SubsequentTermsGrowByRate()
        {
            double totalYearly = 50000;
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = totalYearly,
                AnnualGrowthRate = 10, // 10% → AnnualGrowthRatePercentage = 0.10
                NumberOfYearsProjection = 3
            };

            HomeLoanCalculator.UpdateExpenseProjectionDataByYear(summary, 0);

            var second = summary.ProjectionTerms[1];
            Assert.That(second.GrowthPercentage, Is.EqualTo(0.10).Within(0.001));
            Assert.That(second.TermGrowthAmount, Is.EqualTo(totalYearly * 0.10).Within(0.01));
        }

        [Test]
        public void UpdateExpenseProjectionDataByYear_ZeroGrowthRate_AmountStaysFlat()
        {
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = 40000,
                AnnualGrowthRate = 0,
                NumberOfYearsProjection = 4
            };

            HomeLoanCalculator.UpdateExpenseProjectionDataByYear(summary, 0);

            foreach (var term in summary.ProjectionTerms.Skip(1))
            {
                Assert.That(term.TermGrowthAmount, Is.EqualTo(0));
                Assert.That(term.TermEndAmount, Is.EqualTo(term.TermStartAmount));
            }
        }

        [Test]
        public void UpdateExpenseProjectionDataByYear_AdditionalExpensesApplied()
        {
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = 30000,
                AnnualGrowthRate = 0,
                NumberOfYearsProjection = 2
            };

            HomeLoanCalculator.UpdateExpenseProjectionDataByYear(summary, 5000);

            // First term TermAdjustments = TotalYearly + additional
            Assert.That(summary.ProjectionTerms[0].TermAdjustments, Is.EqualTo(35000));
        }

        // ── UpdateIncomeExpenseProjectionDataByYear ──────────────────────────

        [Test]
        public void UpdateIncomeExpenseProjectionDataByYear_CreatesCorrectNumberOfTerms()
        {
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = 100000,
                AnnualGrowthRate = 3,
                NumberOfYearsProjection = 10
            };

            HomeLoanCalculator.UpdateIncomeExpenseProjectionDataByYear(summary);

            Assert.That(summary.ProjectionTerms.Count, Is.EqualTo(10));
        }

        [Test]
        public void UpdateIncomeExpenseProjectionDataByYear_PersonalExpenseReducesAdjustments()
        {
            double totalYearly = 80000;
            double personalExpense = 20000;
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = totalYearly,
                AnnualGrowthRate = 0,
                NumberOfYearsProjection = 2
            };

            HomeLoanCalculator.UpdateIncomeExpenseProjectionDataByYear(summary, personalExpense);

            Assert.That(summary.ProjectionTerms[0].TermAdjustments, Is.EqualTo(totalYearly - personalExpense));
        }

        [Test]
        public void UpdateIncomeExpenseProjectionDataByYear_GrowthIncreasesEndAmount()
        {
            double totalYearly = 80000;
            var summary = new IncomeExpenseSummary
            {
                TotalYearly = totalYearly,
                AnnualGrowthRate = 5,
                NumberOfYearsProjection = 3
            };

            HomeLoanCalculator.UpdateIncomeExpenseProjectionDataByYear(summary);

            var second = summary.ProjectionTerms[1];
            Assert.That(second.TermEndAmount, Is.GreaterThan(totalYearly));
        }

        // A deposit covering the whole asset leaves the principal at 0, and CalculateHomeLoan
        // then returns an empty PaymentOutput whose TotalNumberPaymentPerYear is 0. Both
        // amortisation builders used to fall over on that — Chunk(0) threw
        // ArgumentOutOfRangeException('size') and the per-term loop divided by zero — which
        // reached the user as an "An unexpected error occurred" dialog.

        private static PaymentSummary SummaryWithZeroPaymentsPerYear() => new()
        {
            Payment = new PaymentOutput { TotalNumberPaymentPerYear = 0 },
            PaymentTerms = [new PaymentPerTermOutput()],
        };

        [Test]
        public void UpdateLoanPaymentAmortizationDataByYear_ZeroPaymentsPerYear_DoesNotThrow()
        {
            var summary = SummaryWithZeroPaymentsPerYear();

            Assert.DoesNotThrow(() => HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByYear(summary));
        }

        [Test]
        public void UpdateLoanPaymentAmortizationDataByTerm_ZeroPaymentsPerYear_DoesNotThrow()
        {
            var summary = SummaryWithZeroPaymentsPerYear();

            Assert.DoesNotThrow(() => HomeLoanCalculator.UpdateLoanPaymentAmortizationDataByTerm(summary));
        }

        [Test]
        public void CalculateHomeLoan_DepositCoversWholeAsset_ReturnsEmptyOutputRatherThanThrowing()
        {
            var output = HomeLoanCalculator.CalculateHomeLoan(0, MakeInput(6.35, 30, 12));

            Assert.That(output, Is.Not.Null);
            Assert.That(output!.TotalNumberPaymentPerYear, Is.Zero,
                "A zero principal should yield an unpopulated output; the amortisation builders " +
                "must then guard against it rather than dividing or chunking by zero.");
        }
    }
}
