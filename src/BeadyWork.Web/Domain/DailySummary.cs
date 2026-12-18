namespace BeadyWork.Web.Domain;

public record DailySummary(DateOnly Date, decimal Total, int Count);

public record ReportPeriod(DateOnly From, DateOnly To)
{
    public const int DefaultDays = 30;
    public const int MaximumDays = 366;

    /// <summary>Returns null when the period is reversed or longer than allowed.</summary>
    public static ReportPeriod? Resolve(DateOnly? from, DateOnly? to, DateOnly today)
    {
        var end = to ?? today;
        var start = from ?? DateOnly.FromDayNumber(Math.Max(0, end.DayNumber - (DefaultDays - 1)));
        var days = end.DayNumber - start.DayNumber + 1;
        return days is >= 1 and <= MaximumDays ? new ReportPeriod(start, end) : null;
    }
}

public record DailyReport(ReportPeriod Period, IReadOnlyList<DailySummary> Days, decimal Total)
{
    /// <summary>Newest day first, with zero for days that have no purchases.</summary>
    public static DailyReport Create(ReportPeriod period, IEnumerable<DailySummary> summaries)
    {
        var byDate = summaries.ToDictionary(s => s.Date);
        var days = new List<DailySummary>();
        for (var number = period.To.DayNumber; number >= period.From.DayNumber; number--)
        {
            var date = DateOnly.FromDayNumber(number);
            days.Add(byDate.GetValueOrDefault(date) ?? new DailySummary(date, 0m, 0));
        }

        return new DailyReport(period, days, days.Sum(d => d.Total));
    }
}
