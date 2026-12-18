using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeadyWork.Web.Data;

public class DailyReportQuery(AppDbContext db)
{
    public async Task<DailyReport> RunAsync(Guid userId, ReportPeriod period)
    {
        var rows = await db.Purchases
            .Where(p => p.UserId == userId && p.PurchasedDate >= period.From && p.PurchasedDate <= period.To)
            .GroupBy(p => p.PurchasedDate)
            .Select(g => new { Date = g.Key, Total = g.Sum(p => p.Amount), Count = g.Count() })
            .ToListAsync();

        return DailyReport.Create(period, rows.Select(r => new DailySummary(r.Date, r.Total, r.Count)));
    }
}
