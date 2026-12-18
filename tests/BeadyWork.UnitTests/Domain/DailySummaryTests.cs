using BeadyWork.Web.Domain;

namespace BeadyWork.UnitTests.Domain;

public class DailySummaryTests
{
    private static readonly DateOnly Today = new(2026, 12, 17);

    [Fact]
    public void Defaults_to_the_last_30_days_including_today()
    {
        var period = ReportPeriod.Resolve(null, null, Today)!;

        Assert.Equal(Today, period.To);
        Assert.Equal(Today.AddDays(-29), period.From);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(365, true)]
    [InlineData(366, false)]
    [InlineData(-1, false)]
    public void Allows_periods_of_1_to_366_days(int extraDays, bool valid) =>
        Assert.Equal(valid, ReportPeriod.Resolve(Today, Today.AddDays(extraDays), Today) is not null);

    [Fact]
    public void Fills_empty_days_with_zero_and_totals_exactly()
    {
        var report = DailyReport.Create(
            new ReportPeriod(Today.AddDays(-2), Today),
            [new DailySummary(Today.AddDays(-2), 0.10m, 1), new DailySummary(Today, 0.20m, 2)]);

        Assert.Equal([0.20m, 0m, 0.10m], report.Days.Select(d => d.Total));
        Assert.Equal(0.30m, report.Total);
    }
}
