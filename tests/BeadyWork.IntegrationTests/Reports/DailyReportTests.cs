using System.Diagnostics;
using BeadyWork.IntegrationTests.Infrastructure;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BeadyWork.IntegrationTests.Reports;

[Collection("app")]
public sealed class DailyReportTests(Containers containers) : IDisposable
{
    private readonly AppFactory _app = new(containers);

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Shows_30_days_with_exact_totals_for_this_user_only()
    {
        var client = _app.SignedIn();
        await client.RecordAsync(PurchaseActions.Form(amount: "0.10", date: "2026-12-15"));
        await client.RecordAsync(PurchaseActions.Form(amount: "0.20", date: "2026-12-15"));
        await client.RecordAsync(PurchaseActions.Form(amount: "5.00", date: "2026-12-17"));
        await _app.SignedIn().RecordAsync(PurchaseActions.Form(amount: "99.00", date: "2026-12-17"));

        var report = await client.GetDocumentAsync("/reports/daily");

        Assert.Equal(30, report.QuerySelectorAll("[data-day]").Length);
        Assert.Equal("0.30 AUD", report.Text("[data-day='2026-12-15'] [data-day-total]"));
        Assert.Equal("0.00 AUD", report.Text("[data-day='2026-12-16'] [data-day-total]"));
        Assert.Equal("5.30 AUD", report.Text("[data-total]"));
        Assert.Equal("/?date=2026-12-15", report.QuerySelector("[data-day='2026-12-15'] a")!.GetAttribute("href"));
    }

    [Theory]
    [InlineData("from=2026-12-17&to=2026-12-01")]
    [InlineData("from=2025-01-01&to=2026-12-17")]
    public async Task An_invalid_period_shows_a_message_and_no_totals(string query)
    {
        var report = await _app.SignedIn().GetDocumentAsync($"/reports/daily?{query}");

        Assert.Contains("1 to 366 days", report.Body!.TextContent);
        Assert.Null(report.QuerySelector("[data-total]"));
    }

    [Fact]
    public async Task An_empty_period_says_so()
    {
        var report = await _app.SignedIn().GetDocumentAsync("/reports/daily");

        Assert.Contains("No purchases in this period", report.Body!.TextContent);
    }

    [Fact]
    public async Task A_year_of_typical_use_renders_in_under_two_seconds()
    {
        var subject = Guid.NewGuid().ToString();
        var client = _app.SignedIn(subject);
        await client.RecordAsync(PurchaseActions.Form());
        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(u => u.Subject == subject);
            db.Purchases.AddRange(Enumerable.Range(0, 3650).Select(i => new Purchase
            {
                Id = Guid.NewGuid(), UserId = user.Id, SubmissionId = Guid.NewGuid(), ProductName = "Item", StoreName = "Shop",
                Amount = 1.01m, Currency = "AUD", PurchasedDate = new DateOnly(2026, 12, 16).AddDays(-(i % 365)),
                PurchasedTime = new TimeOnly(12, 0), TimeZone = "Etc/UTC", CreatedAt = _app.Clock.Now, UpdatedAt = _app.Clock.Now,
            }));
            await db.SaveChangesAsync();
        }

        var timer = Stopwatch.StartNew();
        var report = await client.GetDocumentAsync("/reports/daily?from=2025-12-17&to=2026-12-17");

        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(2), $"Took {timer.Elapsed}");
        Assert.Equal("3,690.00 AUD", report.Text("[data-total]"));
    }
}
