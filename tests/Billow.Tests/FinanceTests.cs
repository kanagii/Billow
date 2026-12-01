using Billow.Services;
using Xunit;

namespace Billow.Tests;

public class BillingScheduleTests
{
    static DateTime D(int y, int m, int d) => new(y, m, d);

    [Fact] public void MonthEnd_DoesNotDrift()
    {
        var anchor = D(2027, 1, 31);
        Assert.Equal(D(2027, 2, 28), BillingSchedule.Occurrence(anchor, "Monthly", 1));
        Assert.Equal(D(2027, 3, 31), BillingSchedule.Occurrence(anchor, "Monthly", 2));
        Assert.Equal(D(2027, 4, 30), BillingSchedule.Occurrence(anchor, "Monthly", 3));
    }

    [Fact] public void MonthEnd_LeapYearFebruary() =>
        Assert.Equal(D(2028, 2, 29), BillingSchedule.Occurrence(D(2028, 1, 31), "Monthly", 1));

    [Fact] public void Yearly_Feb29_ReturnsOnLeapYears()
    {
        var anchor = D(2028, 2, 29);
        Assert.Equal(D(2029, 2, 28), BillingSchedule.Occurrence(anchor, "Yearly", 1));
        Assert.Equal(D(2032, 2, 29), BillingSchedule.Occurrence(anchor, "Yearly", 4));
    }

    [Fact] public void Next_TodayCounts_AsOn() =>
        Assert.Equal(D(2027, 3, 31), BillingSchedule.NextOnOrAfter(D(2027, 1, 31), "Monthly", D(2027, 3, 31)));

    [Fact] public void Next_DayAfter_RollsToNextMonthEnd() =>
        Assert.Equal(D(2027, 4, 30), BillingSchedule.NextOnOrAfter(D(2027, 1, 31), "Monthly", D(2027, 4, 1)));

    [Fact] public void Next_FromMidMonth_KeepsOriginalDay() =>
        Assert.Equal(D(2027, 3, 31), BillingSchedule.NextOnOrAfter(D(2027, 1, 31), "Monthly", D(2027, 3, 1)));

    [Fact] public void Next_FutureAnchor_IsAnchor() =>
        Assert.Equal(D(2027, 6, 5), BillingSchedule.NextOnOrAfter(D(2027, 6, 5), "Monthly", D(2027, 1, 1)));

    [Fact] public void Next_LongGap() =>
        Assert.Equal(D(2026, 12, 15), BillingSchedule.NextOnOrAfter(D(2020, 1, 15), "Monthly", D(2026, 11, 29)));

    [Fact] public void Next_Weekly() =>
        Assert.Equal(D(2027, 1, 25), BillingSchedule.NextOnOrAfter(D(2027, 1, 4), "Weekly", D(2027, 1, 20)));

    [Fact] public void Next_Yearly_AcrossLeap() =>
        Assert.Equal(D(2028, 2, 29), BillingSchedule.NextOnOrAfter(D(2024, 2, 29), "Yearly", D(2027, 3, 1)));

    [Fact] public void Next_IgnoresTimeOfDay() =>
        Assert.Equal(D(2027, 3, 31), BillingSchedule.NextOnOrAfter(D(2027, 1, 31), "Monthly", new DateTime(2027, 3, 31, 23, 59, 0)));
}

public class FinanceTests
{
    [Fact] public void Weekly_NormalisesTo_52Over12()
    {
        Assert.Equal(433.33m, Finance.Round(Finance.MonthlyEquivalent(100m, "Weekly")));
        Assert.Equal(5200m, Finance.YearlyEquivalent(100m, "Weekly"));
    }

    [Fact] public void Yearly_And_Monthly()
    {
        Assert.Equal(100m, Finance.MonthlyEquivalent(1200m, "Yearly"));
        Assert.Equal(149.99m, Finance.MonthlyEquivalent(149.99m, "Monthly"));
        Assert.Equal(1799.88m, Finance.YearlyEquivalent(149.99m, "Monthly"));
    }

    [Fact] public void Decimal_NoBinaryFloatError() =>
        Assert.Equal(0.3m, 0.1m + 0.2m);

    [Fact] public void Usd_UsesExplicitRate()
    {
        Assert.Equal(1160m, Finance.ToPhp(20m, "USD", 58m));
        Assert.Equal(1000m, Finance.ToPhp(20m, "USD", 50m));
        Assert.Equal(549m, Finance.ToPhp(549m, "PHP", 58m));
    }

    [Fact] public void UnknownCurrency_IsNotConverted() =>
        Assert.Null(Finance.ToPhp(10m, "EUR", 58m));

    [Fact] public void Totals_MixPhpAndUsd()
    {
        var t = Finance.Total(new[]
        {
            new BillingLine(549m, "Monthly", "PHP"),
            new BillingLine(20m, "Monthly", "USD"),
            new BillingLine(1200m, "Yearly", "PHP"),
        }, 58m);
        Assert.Equal(549m + 1160m + 100m, t.MonthlyPhp);
        Assert.Equal(549m * 12 + 1160m * 12 + 1200m, t.YearlyPhp);
        Assert.Equal(0, t.Unconverted.Count);
    }

    [Fact] public void Totals_ReportUnconvertedSeparately_NeverAddedIn()
    {
        var t = Finance.Total(new[] { new BillingLine(100m, "Monthly", "PHP"), new BillingLine(10m, "Yearly", "EUR") }, 58m);
        Assert.Equal(100m, t.MonthlyPhp);
        Assert.Equal(1, t.Unconverted.Count);
        Assert.Equal(10m / 12m, t.Unconverted["EUR"]);
    }

    [Fact] public void YearlyTotal_ExactForWeekly()
    {
        var t = Finance.Total(new[] { new BillingLine(100m, "Weekly", "PHP") });
        Assert.Equal(5200m, t.YearlyPhp);
    }

    [Fact] public void Rate_MustBePositive()
    {
        var old = Finance.UsdPhpRate;
        Assert.Throws<ArgumentOutOfRangeException>(() => Finance.UsdPhpRate = 0m);
        Assert.Equal(old, Finance.UsdPhpRate);
    }

    [Fact] public void Rate_Configurable()
    {
        var old = Finance.UsdPhpRate;
        try { Finance.UsdPhpRate = 60m; Assert.Equal(1200m, Finance.ToPhp(20m, "USD")); }
        finally { Finance.UsdPhpRate = old; }
    }

    [Fact] public void Round_HalfAwayFromZero() =>
        Assert.Equal(0.13m, Finance.Round(0.125m));
}

public class CategoryBreakdownTests
{
    static (string, BillingLine) L(string cat, decimal amt, string cycle = "Monthly", string cur = "PHP") => (cat, new BillingLine(amt, cycle, cur));

    [Fact] public void SumsMatchHeadlineTotal_WithMixedCyclesAndCurrencies()
    {
        var items = new[]
        {
            L("Streaming", 549m), L("Streaming", 149m), L("Software", 20m, cur: "USD"),
            L("Software", 1188m, "Yearly"), L("Membership", 250m, "Weekly"), L("Mobile Plan", 999m)
        };
        var rows = Finance.ByCategory(items, usdPhpRate: 58m);
        var headline = Finance.Total(items.Select(i => i.Item2), 58m).MonthlyPhp;

        Assert.Equal(headline, rows.Sum(r => r.MonthlyPhp));
        Assert.Equal(Finance.Round(headline), rows.Sum(r => r.DisplayPhp));
        Assert.Equal(100, rows.Sum(r => r.Percent));
        // Software = $20 x 58 + 1188/12 = 1160 + 99
        Assert.Equal(1259m, rows.Single(r => r.Category == "Software").MonthlyPhp);
        // Weekly converts with x52/12, same as the headline
        Assert.Equal(250m * 52m / 12m, rows.Single(r => r.Category == "Membership").MonthlyPhp);
    }

    [Fact] public void LargestFirst_AndCountsPerCategory()
    {
        var rows = Finance.ByCategory(new[] { L("Other", 100m), L("Streaming", 300m), L("Streaming", 50m) });
        Assert.Equal(new[] { "Streaming", "Other" }, rows.Select(r => r.Category).ToArray());
        Assert.Equal(2, rows[0].Count);
        Assert.Equal(78, rows[0].Percent);   // 350 / 450 = 77.8 -> 78
        Assert.Equal(22, rows[1].Percent);
    }

    [Fact] public void ThreeEqualThirds_StillAddUpTo100AndTheTotal()
    {
        var rows = Finance.ByCategory(new[] { L("A", 100m), L("B", 100m), L("C", 100m) });
        Assert.Equal(100, rows.Sum(r => r.Percent));
        Assert.Equal(new[] { 34, 33, 33 }, rows.Select(r => r.Percent).ToArray());
    }

    [Fact] public void Centavos_AddUpAfterRounding()
    {
        // Weekly 100 -> 433.333..., three of them: each displays 433.33 or 433.34, total 1300.00
        var rows = Finance.ByCategory(new[] { L("A", 100m, "Weekly"), L("B", 100m, "Weekly"), L("C", 100m, "Weekly") });
        Assert.Equal(1300.00m, rows.Sum(r => r.DisplayPhp));
    }

    [Fact] public void ZeroAndEmpty_AreLeftOut()
    {
        Assert.Empty(Finance.ByCategory(Array.Empty<(string, BillingLine)>()));
        var rows = Finance.ByCategory(new[] { L("Free", 0m), L("Paid", 10m) });
        Assert.Single(rows);
        Assert.Equal(100, rows[0].Percent);
    }
}
