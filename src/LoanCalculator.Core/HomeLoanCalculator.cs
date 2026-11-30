using System.Globalization;
using LoanCalculator.Core.Models;
using LoanCalculator.Core.Models.Income.Summary;
using LoanCalculator.Core.StampDuty;

namespace LoanCalculator.Core
{
    public class HomeLoanCalculator
    {
        private static StampDutyCalculator _stampDutyCalculator;
        public static StampDutyCalculator StampDutyCalculator => _stampDutyCalculator ?? new StampDutyCalculator();

        public static PaymentOutput? CalculateHomeLoan(double principal, HomeLoanRepaymentInput repaymentInput)
        {
            PaymentOutput? paymentOutput = new PaymentOutput();

            if (principal <= 0 || repaymentInput.TotalNumberOfPaymentsWithInTermPeriod <= 0 || repaymentInput.TotalNumberPaymentPerYear <= 0)
                return paymentOutput;

            if (repaymentInput.InterestRate == 0)
            {
                paymentOutput.InterestRatePercentage = 0;
                paymentOutput.TermInterestRate = 0;

                paymentOutput.Numerator = 0;
                paymentOutput.Denominator = 0;

                paymentOutput.TermPayment = principal / repaymentInput.TotalNumberOfPaymentsWithInTermPeriod;

                // Calculate the total payment
                paymentOutput.TotalPayment = paymentOutput.TermPayment * repaymentInput.TotalNumberOfPaymentsWithInTermPeriod;
                paymentOutput.TotalInterestPayment = paymentOutput.TotalPayment - principal;
                paymentOutput.TotalNumberPaymentPerYear = repaymentInput.TotalNumberPaymentPerYear;

                return paymentOutput;
            }

            // Convert the interest rate from a percentage to a decimal
            paymentOutput.InterestRatePercentage = repaymentInput.InterestRate / 100.0;

            // Calculate the monthly interest rate
            paymentOutput.TermInterestRate = paymentOutput.InterestRatePercentage / repaymentInput.TotalNumberPaymentPerYear;

            // Calculate the monthly payment
            paymentOutput.Numerator = paymentOutput.TermInterestRate * Math.Pow((1 + paymentOutput.TermInterestRate), repaymentInput.TotalNumberOfPaymentsWithInTermPeriod);
            paymentOutput.Denominator = Math.Pow((1 + paymentOutput.TermInterestRate), repaymentInput.TotalNumberOfPaymentsWithInTermPeriod) - 1;
            paymentOutput.TermPayment = principal * (paymentOutput.Numerator / paymentOutput.Denominator);

            // Calculate the total payment
            paymentOutput.TotalPayment = paymentOutput.TermPayment * repaymentInput.TotalNumberOfPaymentsWithInTermPeriod;
            paymentOutput.TotalInterestPayment = paymentOutput.TotalPayment - principal;
            paymentOutput.TotalNumberPaymentPerYear = repaymentInput.TotalNumberPaymentPerYear;

            return paymentOutput;
        }
        /// <summary>
        /// Works out the repayment figures for a loan. Cheap: no per-payment schedule is built.
        /// </summary>
        /// <remarks>
        /// <para>This used to build the full payment-by-payment schedule as well — one object per
        /// payment across the whole term, so 360 for a monthly 30-year loan and <b>1,560 for a
        /// weekly one</b>. It is called from <c>LoanViewModel.EventsTriggerPriceUpdate</c>, which
        /// runs on every change to any loan figure: every keystroke in the asset field and every
        /// pixel of the deposit slider. The schedule was then discarded unread in almost every
        /// case, because its only consumer is the amortisation builder below, reached from the
        /// Schedule page, the PDF export and two one-off syncs.</para>
        ///
        /// <para>Call <see cref="BuildPaymentSchedule"/> when the schedule is actually wanted; the
        /// amortisation builders do it themselves, so existing callers need no change.</para>
        /// </remarks>
        public static PaymentSummary? CalculateHomeLoanPayments(double principal, HomeLoanRepaymentInput repaymentInput)
        {
            PaymentSummary? paymentSummary = new PaymentSummary
            {
                PaymentTerms = new List<PaymentPerTermOutput>(),

                // Kept so the schedule can be built later from the summary alone.
                SchedulePrincipal = principal,
                ScheduleTotalPayments = repaymentInput.TotalNumberOfPaymentsWithInTermPeriod,
            };

            paymentSummary.Payment = CalculateHomeLoan(principal, repaymentInput);

            return paymentSummary;
        }

        /// <summary>
        /// Fills in <see cref="PaymentSummary.PaymentTerms"/> — one row per payment across the term.
        /// </summary>
        /// <remarks>
        /// Idempotent: returns immediately if the schedule is already built, so the amortisation
        /// builders can both call it and only the first pays for it. A fresh
        /// <see cref="CalculateHomeLoanPayments"/> produces an empty list again, which is what makes
        /// a changed loan rebuild rather than serve a stale schedule.
        /// </remarks>
        public static void BuildPaymentSchedule(PaymentSummary? paymentSummary)
        {
            if (paymentSummary?.Payment == null) return;

            paymentSummary.PaymentTerms ??= new List<PaymentPerTermOutput>();
            if (paymentSummary.PaymentTerms.Count > 0) return;

            // Calculate the breakdown of principal and interest for each payment
            double remainingPrincipal = paymentSummary.SchedulePrincipal;
            double totalPaymentInTerm = 0;
            for (int i = 1; i <= paymentSummary.ScheduleTotalPayments; i++)
            {
                PaymentPerTermOutput payment = new PaymentPerTermOutput();
                payment.TermNumber = i;

                // Calculate the interest amount for this payment
                double interestAmount = remainingPrincipal * paymentSummary.Payment.TermInterestRate;
                payment.InterestAmount = interestAmount;

                // Calculate the principal amount for this payment
                double principalAmount = paymentSummary.Payment.TermPayment - interestAmount;
                payment.PrincipalAmount = principalAmount;

                // Calculate the remaining principal after this payment
                remainingPrincipal -= principalAmount;
                payment.PaymentAmount = paymentSummary.Payment.TermPayment;

                totalPaymentInTerm += paymentSummary.Payment.TermPayment;
                payment.TotalPayments += totalPaymentInTerm;

                paymentSummary.PaymentTerms.Add(payment);
            }
        }

        public static void UpdateLoanPaymentAmortizationDataByYear(PaymentSummary? paymentSummary, DateTime? asOf = null)
        {
            // The schedule is no longer built by CalculateHomeLoanPayments — it is built here, on
            // the path that actually needs it. Callers are unchanged.
            BuildPaymentSchedule(paymentSummary);

            if (paymentSummary == null || paymentSummary.Payment == null || paymentSummary.PaymentTerms == null || paymentSummary.PaymentTerms.Count == 0) return;

            // CalculateHomeLoan returns an empty PaymentOutput when the principal is <= 0 — which
            // happens whenever the deposit covers the whole asset — leaving this at 0. Chunk(0)
            // throws ArgumentOutOfRangeException('size'), surfacing as an "unexpected error" dialog.
            if (paymentSummary.Payment.TotalNumberPaymentPerYear <= 0) return;

            // Payments are dated from the CURRENT period, not from 1 January: the first payment falls
            // this month, so in November a monthly loan's first row is the current year holding two
            // payments (Nov, Dec), then whole years, then a partial final year. Chunking by
            // payments-per-year instead labelled the first twelve payments "next year" and left the
            // current year at zero.
            var perYear = paymentSummary.Payment.TotalNumberPaymentPerYear;
            var start = (asOf ?? DateTime.Today).Date;
            var firstOfMonth = new DateTime(start.Year, start.Month, 1);

            DateTime PaymentDate(int index) => perYear switch
            {
                12 => firstOfMonth.AddMonths(index),
                24 => firstOfMonth.AddMonths(index / 2),
                52 => start.AddDays(7 * index),
                _ => firstOfMonth.AddMonths((int)(index * 12.0 / perYear)),
            };

            var byYear = paymentSummary.PaymentTerms
                .Select((t, i) => (Term: t, Year: PaymentDate(i).Year))
                .GroupBy(x => x.Year)
                .OrderBy(g => g.Key)
                .ToList();

            paymentSummary.PaymentAmortizationTerms = new List<PaymentAmortisationOutput>();

            // Outstanding balance starts at the loan principal (total repayable minus total interest)
            double remainingBalance = paymentSummary.Payment.TotalPayment - paymentSummary.Payment.TotalInterestPayment;

            for (int i = 0; i < byYear.Count; i++)
            {
                var rows = byYear[i].Select(x => x.Term).ToList();
                var yearPrincipal = rows.Sum(x => x.PrincipalAmount);
                remainingBalance -= yearPrincipal;

                var amortizationOutput = new PaymentAmortisationOutput
                {
                    TermNumber = i + 1,
                    DateTimeOfPayment = new DateTime(byYear[i].Key, 1, 1),
                    InterestAmount = rows.Sum(x => x.InterestAmount),
                    PrincipalAmount = yearPrincipal,
                    PaymentAmount = rows.Sum(x => x.PaymentAmount),
                    BalanceAmount = remainingBalance
                };
                amortizationOutput.PaymentPeriod = byYear[i].Key.ToString();
                paymentSummary.PaymentAmortizationTerms.Add(amortizationOutput);
            }
            paymentSummary.PaymentAmortizationTerms.Last().BalanceAmount = 0;
        }
        public static void UpdateLoanPaymentAmortizationDataByTerm(PaymentSummary? paymentSummary)
        {
            BuildPaymentSchedule(paymentSummary);

            // Same zero-principal case as UpdateLoanPaymentAmortizationDataByYear. Here a
            // TotalNumberPaymentPerYear of 0 would divide by zero in the loop below.
            if (paymentSummary == null || paymentSummary.Payment == null || paymentSummary.Payment.TotalNumberPaymentPerYear <= 0) return;

            paymentSummary.PaymentAmortizationTerms = new List<PaymentAmortisationOutput>();
            var incrementDate = new DateTime(DateTime.Now.Year, 01, 01);

            paymentSummary.PaymentAmortizationTerms.Add(new PaymentAmortisationOutput
            {
                TermNumber = 0,
                DateTimeOfPayment = incrementDate,
                InterestAmount = 0,
                PrincipalAmount = 0,
                PaymentAmount = 0,
                PaymentPeriod = incrementDate.Year.ToString(),
                BalanceAmount = paymentSummary.Payment.TotalPayment
            });

            int periodCounter = 1;
            int currentYear = incrementDate.Year;

            for (int i = 0; i < paymentSummary.PaymentTerms.Count; i++)
            {
                PaymentAmortisationOutput amortizationOutput = new PaymentAmortisationOutput();
                amortizationOutput.TermNumber = i + 1;
                if (i % paymentSummary.Payment.TotalNumberPaymentPerYear == 0)
                {
                    currentYear++;
                    periodCounter = 0;
                    incrementDate = new DateTime(currentYear, 01, 01);
                }
                else
                {
                    if (paymentSummary.Payment.TotalNumberPaymentPerYear == 12)
                    {
                        incrementDate = new DateTime(currentYear, periodCounter + 1, 01);
                    }
                    else if (paymentSummary.Payment.TotalNumberPaymentPerYear == 24)
                    {
                        incrementDate = new DateTime(currentYear, ((i / 2) % 12) + 1, 01);
                    }
                    else if (paymentSummary.Payment.TotalNumberPaymentPerYear == 52)
                    {
                        incrementDate = new DateTime(currentYear, 01, 01).AddDays(periodCounter * 7);
                    }
                    else
                    {

                    }
                }

                periodCounter++;

                amortizationOutput.DateTimeOfPayment = incrementDate;


                //amortizationOutput.DateTimeOfPayment = new DateTime(currentYear, periodCounter, 01) //need to change logic to get from increment. compute date here for all types
                amortizationOutput.InterestAmount = paymentSummary.PaymentTerms[i].InterestAmount;
                amortizationOutput.PrincipalAmount = paymentSummary.PaymentTerms[i].PrincipalAmount;
                amortizationOutput.PaymentAmount = paymentSummary.PaymentTerms[i].PaymentAmount;

                amortizationOutput.PaymentPeriod = ReadableDateOnDataTableAmortization(amortizationOutput.DateTimeOfPayment, paymentSummary.Payment.TotalNumberPaymentPerYear);

                paymentSummary.PaymentAmortizationTerms.Add(amortizationOutput);
                amortizationOutput.BalanceAmount = paymentSummary.Payment.TotalPayment - paymentSummary.PaymentAmortizationTerms.Sum(f => f.PaymentAmount);
            }
            paymentSummary.PaymentAmortizationTerms.Last().BalanceAmount = 0;
        }
        private static string ReadableDateOnDataTableAmortization(DateTime dateTime, int totalPaymentsPerYear)
        {
            if (totalPaymentsPerYear == 12)
            {
                return $"{dateTime.Year}, {CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(dateTime.Month)}";
            }
            else if (totalPaymentsPerYear == 24)
            {
                return $"{dateTime.Year}, {CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(dateTime.Month)}";
            }
            else if (totalPaymentsPerYear == 52)
            {
                return $"{dateTime.Year}, {CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(dateTime.Month)}, Week {CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(dateTime, CultureInfo.CurrentCulture.DateTimeFormat.CalendarWeekRule, CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek)}";
            }
            else
            {
                return dateTime.Year.ToString();
            }
        }


        public static void UpdateExpenseProjectionDataByYear(IncomeExpenseSummary expenseSummary,
            double additionalExpensesFromNewProperty
            )
        {
                        // Built into a LOCAL list and published in one assignment at the end.
            //
            // This used to assign `summary.ProjectionTerms = new List<...>()` first and then Add
            // into it, which is not safe against being called twice at once — and it IS called
            // twice at once. The projection switches set a view-model property whose setter fires
            // `_ = UpdateProjectionDataAsync()` (fire-and-forget), while the page's own handler
            // separately calls ScheduleProjectionRefresh, which recomputes synchronously. The two
            // overlap: one call would replace the list with an empty one while the other sat
            // between its Add and its `.Last()`, throwing "Sequence contains no elements" from
            // inside a background task with no caller to report it.
            //
            // Found by a unit test that toggled a switch and read the total back. Same family as
            // the un-coordinated fire-and-forget writes to namevaluedata.json in CLAUDE.md.
            //
            // Building locally means concurrent callers each build their own list and the last
            // assignment wins. A reader therefore always sees a complete list, never a torn or
            // empty one — which also removes the crash path in ProjectTotalYearly, where `.Last()`
            // on an empty list throws rather than yielding null.
            var terms = new List<IncomeExpenseProjectionOutput>();

            var incrementDate = new DateTime(DateTime.Now.Year, 01, 01);

            terms.Add(new IncomeExpenseProjectionOutput
            {
                TermNumber = 0,
                DateTimeOfPayment = incrementDate,
                PaymentPeriod = incrementDate.Year.ToString(),

                GrowthPercentage = 0,
                TermGrowthAmount = 0,
                TermStartAmount = expenseSummary.TotalYearly ,
                TermAdjustments = expenseSummary.TotalYearly + additionalExpensesFromNewProperty,
                TermEndAmount = expenseSummary.TotalYearly,
            });

            terms.Last().IncomeExpenseAmount = terms.Sum(f => f.TermAdjustments);

            for (int year = 1; year < expenseSummary.NumberOfYearsProjection; year++)
            {
                IncomeExpenseProjectionOutput amortizationOutput = new IncomeExpenseProjectionOutput
                {
                    TermNumber = year + 1,
                    DateTimeOfPayment = incrementDate.AddYears(year + 1),
                    PaymentPeriod = incrementDate.AddYears(year + 1).Year.ToString(),

                    GrowthPercentage = expenseSummary.AnnualGrowthRatePercentage,
                    TermStartAmount = terms.Last().TermEndAmount,
                };

                if (amortizationOutput.GrowthPercentage != 0)
                {
                    amortizationOutput.TermGrowthAmount = amortizationOutput.TermStartAmount * amortizationOutput.GrowthPercentage;
                    amortizationOutput.TermEndAmount = amortizationOutput.TermStartAmount + amortizationOutput.TermGrowthAmount;
                }
                else
                {
                    amortizationOutput.TermGrowthAmount = 0;
                    amortizationOutput.TermEndAmount = amortizationOutput.TermStartAmount;
                }

                amortizationOutput.TermAdjustments = amortizationOutput.TermEndAmount + additionalExpensesFromNewProperty;

                terms.Add(amortizationOutput);

                terms.Last().IncomeExpenseAmount = terms.Sum(f => f.TermAdjustments);
            }

            expenseSummary.ProjectionTerms = terms;
        }

        /// <summary>
        /// Refer: Reference_IncomeExpenseProjectionCalculation.xlsx
        /// </summary>
        /// <param name="incomeSummary"></param>
        /// <param name="summaryAdditionalDataNotRequired"></param>
        /// <param name="personalExpense"></param>
        /// <param name="propertyExpense"></param>
        public static void UpdateIncomeExpenseProjectionDataByYear(
            IncomeExpenseSummary incomeSummary,
            double personalExpense = 0)
        {
                        // Built into a LOCAL list and published in one assignment at the end.
            //
            // This used to assign `summary.ProjectionTerms = new List<...>()` first and then Add
            // into it, which is not safe against being called twice at once — and it IS called
            // twice at once. The projection switches set a view-model property whose setter fires
            // `_ = UpdateProjectionDataAsync()` (fire-and-forget), while the page's own handler
            // separately calls ScheduleProjectionRefresh, which recomputes synchronously. The two
            // overlap: one call would replace the list with an empty one while the other sat
            // between its Add and its `.Last()`, throwing "Sequence contains no elements" from
            // inside a background task with no caller to report it.
            //
            // Found by a unit test that toggled a switch and read the total back. Same family as
            // the un-coordinated fire-and-forget writes to namevaluedata.json in CLAUDE.md.
            //
            // Building locally means concurrent callers each build their own list and the last
            // assignment wins. A reader therefore always sees a complete list, never a torn or
            // empty one — which also removes the crash path in ProjectTotalYearly, where `.Last()`
            // on an empty list throws rather than yielding null.
            var terms = new List<IncomeExpenseProjectionOutput>();

            var incrementDate = new DateTime(DateTime.Now.Year, 01, 01);

            terms.Add(new IncomeExpenseProjectionOutput
            {
                TermNumber = 0,
                DateTimeOfPayment = incrementDate,
                PaymentPeriod = incrementDate.Year.ToString(),

                GrowthPercentage = 0,
                TermGrowthAmount = 0,
                TermStartAmount = incomeSummary.TotalYearly,
                TermAdjustments = incomeSummary.TotalYearly - personalExpense,
                TermEndAmount = incomeSummary.TotalYearly,
            });

            terms.Last().IncomeExpenseAmount = terms.Sum(f => f.TermAdjustments);

            for (int year = 1; year < incomeSummary.NumberOfYearsProjection; year++)
            {
                IncomeExpenseProjectionOutput amortizationOutput = new IncomeExpenseProjectionOutput
                {
                    TermNumber = year + 1,
                    DateTimeOfPayment = incrementDate.AddYears(year + 1),
                    PaymentPeriod = incrementDate.AddYears(year + 1).Year.ToString(),

                    GrowthPercentage = incomeSummary.AnnualGrowthRatePercentage,
                    TermStartAmount = terms.Last().TermEndAmount,
                };

                if (amortizationOutput.GrowthPercentage != 0)
                {
                    amortizationOutput.TermGrowthAmount = amortizationOutput.TermStartAmount * amortizationOutput.GrowthPercentage;
                    amortizationOutput.TermEndAmount = amortizationOutput.TermStartAmount + amortizationOutput.TermGrowthAmount;
                }
                else
                {
                    amortizationOutput.TermGrowthAmount = 0;
                    amortizationOutput.TermEndAmount = amortizationOutput.TermStartAmount;
                }
                
                amortizationOutput.TermAdjustments = amortizationOutput.TermEndAmount - personalExpense;
                
                terms.Add(amortizationOutput);

                terms.Last().IncomeExpenseAmount = terms.Sum(f => f.TermAdjustments);
            }

            incomeSummary.ProjectionTerms = terms;
        }

    }
}
