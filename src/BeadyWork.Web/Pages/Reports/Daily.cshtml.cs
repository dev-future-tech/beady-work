using System.Globalization;
using BeadyWork.Web.Auth;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeadyWork.Web.Pages.Reports;

public class DailyModel(CurrentUser currentUser, DailyReportQuery query, TimeProvider clock) : PageModel
{
    public DailyReport? Report { get; private set; }
    public string Currency { get; private set; } = "";
    public string? From { get; private set; }
    public string? To { get; private set; }

    public async Task OnGetAsync(string? from, string? to)
    {
        var user = await currentUser.GetAsync();
        Currency = user.Currency;
        var today = TimeZones.LocalNow(TimeZones.Find(user.TimeZone)!, clock.GetUtcNow()).Date;
        var period = ReportPeriod.Resolve(Parse(from), Parse(to), today);
        From = period?.From.ToString("yyyy-MM-dd") ?? from;
        To = period?.To.ToString("yyyy-MM-dd") ?? to;
        Report = period is null ? null : await query.RunAsync(user.Id, period);
    }

    private static DateOnly? Parse(string? text) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
}
