using BeadyWork.Web.Auth;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeadyWork.Web.Pages.Purchases;

public class DeleteModel(CurrentUser currentUser, PurchaseStore purchases) : PageModel
{
    public Purchase Purchase { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAsync(Guid id)
    {
        if (!await LoadAsync(id))
        {
            return NotFound();
        }

        await purchases.DeleteAsync(Purchase);
        return Redirect($"/?date={Purchase.PurchasedDate:yyyy-MM-dd}");
    }

    private async Task<bool> LoadAsync(Guid id)
    {
        var user = await currentUser.GetAsync();
        var found = await purchases.GetAsync(user.Id, id);
        Purchase = found!;
        return found is not null;
    }
}
