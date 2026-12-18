using BeadyWork.Web.Auth;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using BeadyWork.Web.Storage;
using Microsoft.AspNetCore.Mvc;

namespace BeadyWork.Web.Pages.Purchases;

[RequestSizeLimit(MaximumRequestBytes)]
public class EditModel(CurrentUser currentUser, PurchaseStore purchases, PhotoService photos, TimeProvider clock) : PurchaseForm
{
    [BindProperty] public uint Version { get; set; }
    [BindProperty] public bool RemovePhoto { get; set; }

    public Guid Id { get; private set; }
    public bool HasPhoto { get; private set; }
    public bool NotSaved { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, bool notSaved)
    {
        var user = await currentUser.GetAsync();
        var purchase = await purchases.GetAsync(user.Id, id);
        if (purchase is null)
        {
            return NotFound();
        }

        (Id, Currency, HasPhoto, NotSaved) = (id, purchase.Currency, purchase.Photo is not null, notSaved);
        ProductName = purchase.ProductName;
        StoreName = purchase.StoreName;
        Amount = Money.Number(purchase.Amount, purchase.Currency);
        Date = purchase.PurchasedDate.ToString("yyyy-MM-dd");
        Time = purchase.PurchasedTime.ToString("HH:mm");
        Version = purchase.Version;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, CancellationToken cancel)
    {
        var user = await currentUser.GetAsync();
        var purchase = await purchases.GetAsync(user.Id, id);
        if (purchase is null)
        {
            return NotFound();
        }

        (Id, Currency, HasPhoto) = (id, purchase.Currency, purchase.Photo is not null);

        // An unchanged date and time keep the zone they were entered in.
        var moved = Date != purchase.PurchasedDate.ToString("yyyy-MM-dd") || Time != purchase.PurchasedTime.ToString("HH:mm");
        var zone = moved ? user.TimeZone : purchase.TimeZone;
        var now = clock.GetUtcNow();
        var validation = PurchaseRules.Validate(Input, purchase.Currency, TimeZones.Find(zone)!, now);
        AddErrors(validation);

        StagedPhoto? staged = null;
        if (validation.IsValid && Photo is not null)
        {
            try
            {
                staged = await photos.StageAsync(Photo, user.Id, cancel);
            }
            catch (PhotoRejectedException e)
            {
                ModelState.AddModelError("Photo", e.Message);
            }
            catch (ObjectStoreException)
            {
                ModelState.AddModelError("Photo", "The photo could not be uploaded. Try again, or save without choosing one.");
            }
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var values = validation.Values!;
        purchase.ProductName = values.ProductName;
        purchase.StoreName = values.StoreName;
        purchase.Amount = values.Amount;
        purchase.PurchasedDate = values.Date;
        purchase.PurchasedTime = values.Time;
        purchase.TimeZone = zone;
        purchase.UpdatedAt = now;

        if (!await purchases.UpdateAsync(purchase, Version, staged, RemovePhoto))
        {
            ModelState.AddModelError("", "This purchase was changed somewhere else. Reload the page and try again.");
            return Page();
        }

        return Redirect($"/?date={values.Date:yyyy-MM-dd}");
    }
}
