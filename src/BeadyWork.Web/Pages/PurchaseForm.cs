using BeadyWork.Web.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BeadyWork.Web.Pages;

/// <summary>The fields shared by the new and edit forms. Text is kept as typed so it can be shown again.</summary>
public abstract class PurchaseForm : PageModel
{
    public const long MaximumRequestBytes = 30 * 1024 * 1024;

    [BindProperty] public string? ProductName { get; set; }
    [BindProperty] public string? StoreName { get; set; }
    [BindProperty] public string? Amount { get; set; }
    [BindProperty] public string? Date { get; set; }
    [BindProperty] public string? Time { get; set; }
    [BindProperty] public IFormFile? Photo { get; set; }

    public string Currency { get; protected set; } = "";

    public PurchaseInput Input => new(ProductName, StoreName, Amount, Date, Time);

    protected void AddErrors(PurchaseValidation validation)
    {
        foreach (var (key, message) in validation.Errors)
        {
            ModelState.AddModelError(key, message);
        }
    }

    public string? Error(string key) =>
        ModelState.TryGetValue(key, out var entry) ? entry.Errors.FirstOrDefault()?.ErrorMessage : null;
}
