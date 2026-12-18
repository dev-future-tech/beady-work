using BeadyWork.Web.Auth;
using BeadyWork.Web.Data;
using BeadyWork.Web.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeadyWork.Web.Pages.Purchases;

public class PhotoModel(CurrentUser currentUser, PurchaseStore purchases, IObjectStore store) : PageModel
{
    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancel)
    {
        var user = await currentUser.GetAsync();
        var photo = (await purchases.GetAsync(user.Id, id))?.Photo;
        if (photo is null)
        {
            return NotFound();
        }

        try
        {
            var content = await store.GetAsync(photo.ObjectKey, cancel);
            if (content is null)
            {
                return NotFound();
            }

            Response.Headers.CacheControl = "private, no-store";
            return File(content, photo.ContentType);
        }
        catch (ObjectStoreException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
