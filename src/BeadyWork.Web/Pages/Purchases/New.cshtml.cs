using BeadyWork.Web.Auth;
using BeadyWork.Web.Data;
using BeadyWork.Web.Domain;
using BeadyWork.Web.Storage;
using Microsoft.AspNetCore.Mvc;

namespace BeadyWork.Web.Pages.Purchases;

[RequestSizeLimit(MaximumRequestBytes)]
public class NewModel(CurrentUser currentUser, PurchaseStore purchases, PhotoService photos, TimeProvider clock) : PurchaseForm
{
    [BindProperty] public Guid SubmissionId { get; set; }
    [BindProperty] public string? Action { get; set; }

    public bool NotSaved { get; private set; }
    public bool Saved { get; private set; }
    public bool OfferSaveWithoutPhoto { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid? from, bool saved, bool notSaved)
    {
        var user = await currentUser.GetAsync();
        Currency = user.Currency;
        var (date, time) = TimeZones.LocalNow(TimeZones.Find(user.TimeZone)!, clock.GetUtcNow());

        if (from is { } id)
        {
            var previous = await purchases.GetAsync(user.Id, id);
            if (previous is null)
            {
                return NotFound();
            }

            (date, time, StoreName) = (previous.PurchasedDate, previous.PurchasedTime, previous.StoreName);
        }

        Date = date.ToString("yyyy-MM-dd");
        Time = time.ToString("HH:mm");
        SubmissionId = Guid.NewGuid();
        (Saved, NotSaved) = (saved, notSaved);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancel)
    {
        var user = await currentUser.GetAsync();
        Currency = user.Currency;
        var now = clock.GetUtcNow();
        var validation = PurchaseRules.Validate(Input, user.Currency, TimeZones.Find(user.TimeZone)!, now);
        AddErrors(validation);

        StagedPhoto? staged = null;
        if (validation.IsValid && Photo is not null && Action != "nophoto")
        {
            try
            {
                staged = await photos.StageAsync(Photo, user.Id, cancel);
            }
            catch (PhotoRejectedException e)
            {
                PhotoFailed(e.Message);
            }
            catch (ObjectStoreException)
            {
                PhotoFailed("The photo could not be uploaded. Try again, or save without it.");
            }
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var values = validation.Values!;
        var purchase = new Purchase
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SubmissionId = SubmissionId == Guid.Empty ? Guid.NewGuid() : SubmissionId,
            ProductName = values.ProductName,
            StoreName = values.StoreName,
            Amount = values.Amount,
            Currency = user.Currency,
            PurchasedDate = values.Date,
            PurchasedTime = values.Time,
            TimeZone = user.TimeZone,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var savedId = await purchases.CreateAsync(purchase, staged);

        return Action == "another"
            ? Redirect($"/purchases/new?from={savedId}&saved=true")
            : Redirect($"/?date={values.Date:yyyy-MM-dd}");
    }

    private void PhotoFailed(string message)
    {
        ModelState.AddModelError("Photo", message);
        OfferSaveWithoutPhoto = true;
    }
}
