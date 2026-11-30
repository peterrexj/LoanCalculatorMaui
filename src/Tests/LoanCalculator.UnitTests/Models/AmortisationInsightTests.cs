using LoanCalculator.Core.Models;

namespace LoanCalculator.UnitTests.Models
{
    [TestFixture]
    public class AmortisationInsightTests
    {
        private static PaymentAmortisationOutput Year(int year, double interest, double principal, double balance) => new()
        {
            DateTimeOfPayment = new DateTime(year, 6, 1),
            InterestAmount = interest,
            PrincipalAmount = principal,
            BalanceAmount = balance,
        };

        // A 100k loan: interest leads for two years, then principal; balance halves in year three.
        private static readonly List<PaymentAmortisationOutput> Schedule =
        [
            Year(2030, 6000, 4000, 90000),
            Year(2031, 5000, 5000, 78000),
            Year(2032, 4000, 6000, 48000),
            Year(2033, 2000, 8000, 0),
        ];

        [Test]
        public void HalfRepaidYear_IsTheFirstYearAtOrBelowHalfTheLoan()
            => Assert.That(AmortisationInsight.HalfRepaidYear(Schedule, 100_000), Is.EqualTo(2032));

        [Test]
        public void HalfRepaidYear_AtExactlyHalf_Counts()
            => Assert.That(AmortisationInsight.HalfRepaidYear([Year(2030, 1, 1, 50_000)], 100_000), Is.EqualTo(2030));

        [Test]
        public void PrincipalOvertakesInterest_NeedsPrincipalStrictlyAhead()
            // 2031 is level (5000 v 5000), so it has not overtaken yet.
            => Assert.That(AmortisationInsight.PrincipalOvertakesInterestYear(Schedule), Is.EqualTo(2032));

        [Test]
        public void ReadsTheScheduleInYearOrder_NotListOrder()
            => Assert.That(AmortisationInsight.HalfRepaidYear(Schedule.AsEnumerable().Reverse().ToList(), 100_000), Is.EqualTo(2032));

        [Test]
        public void NoScheduleOrNoLoan_GivesNull()
        {
            Assert.Multiple(() =>
            {
                Assert.That(AmortisationInsight.HalfRepaidYear(null, 100_000), Is.Null);
                Assert.That(AmortisationInsight.HalfRepaidYear([], 100_000), Is.Null);
                Assert.That(AmortisationInsight.HalfRepaidYear(Schedule, 0), Is.Null);
                Assert.That(AmortisationInsight.PrincipalOvertakesInterestYear(null), Is.Null);
                Assert.That(AmortisationInsight.PrincipalOvertakesInterestYear([]), Is.Null);
            });
        }

        [Test]
        public void DecadeInterestShare_IsSummedOverTheDecade_SoAnEmptyYearCannotSkewIt()
        {
            // 2030 pays nothing (like a loan's partial first year); the share must come from the totals.
            var years = new List<PaymentAmortisationOutput>
            {
                Year(2030, 0, 0, 100_000),
                Year(2031, 6000, 4000, 96_000),
                Year(2032, 4000, 6000, 90_000),
            };
            var decade = new AmortisationDecade("2030–2032", "", "", "", "", years, false);

            Assert.That(decade.InterestShare, Is.EqualTo(0.5).Within(1e-9));
        }

        [Test]
        public void DecadeInterestShare_WithNoPayments_IsZero()
            => Assert.That(new AmortisationDecade("2030", "", "", "", "", [Year(2030, 0, 0, 1)], false).InterestShare, Is.EqualTo(0));
    }
}
