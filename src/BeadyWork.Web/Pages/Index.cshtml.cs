using System.Globalization;
using BeadyWork.Web.Auth;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeadyWork.Web.Pages;

public class IndexModel(CurrentUser currentUser, PurchaseStore purchases, TimeProvider clock) : PageModel
{
    public DateOnly Day { get; private set; }
    public string Currency { get; private set; } = "";
    public IReadOnlyList<Purchase> Purchases { get; private set; } = [];

    public async Task OnGetAsync(string? date)
    {
        var user = await currentUser.GetAsync();
        Currency = user.Currency;
        Day = DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : TimeZones.LocalNow(TimeZones.Find(user.TimeZone)!, clock.GetUtcNow()).Date;
        Purchases = await purchases.ListAsync(user.Id, Day);
    }
}
