using System.Globalization;

namespace BeadyWork.Web.Domain;

public record PurchaseInput(string? ProductName, string? StoreName, string? Amount, string? Date, string? Time);

public record PurchaseValues(string ProductName, string StoreName, decimal Amount, DateOnly Date, TimeOnly Time);

public record PurchaseValidation(PurchaseValues? Values, IReadOnlyDictionary<string, string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

public static class PurchaseRules
{
    public static PurchaseValidation Validate(PurchaseInput input, string currency, TimeZoneInfo zone, DateTimeOffset now)
    {
        var errors = new Dictionary<string, string>();
        var product = Name(input.ProductName, "ProductName", "product name", errors);
        var store = Name(input.StoreName, "StoreName", "store name", errors);

        if (!Money.TryParse(input.Amount, out var amount))
        {
            errors["Amount"] = "Enter the amount as a number, such as 12.50.";
        }
        else if (amount <= 0)
        {
            errors["Amount"] = "The amount must be greater than zero.";
        }
        else if (amount > Money.Maximum)
        {
            errors["Amount"] = "The amount is too large.";
        }
        else if (!Money.HasAllowedDecimals(amount, currency))
        {
            errors["Amount"] = $"{currency} allows at most {Money.Decimals(currency)} decimal places.";
        }

        var hasDate = DateOnly.TryParseExact(input.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date);
        if (!hasDate)
        {
            errors["Date"] = "Enter the purchase date.";
        }

        var hasTime = TimeOnly.TryParseExact(input.Time, ["HH:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time);
        if (!hasTime)
        {
            errors["Time"] = "Enter the purchase time.";
        }

        time = new TimeOnly(time.Hour, time.Minute);
        if (hasDate && hasTime && date.Year >= 1900 && TimeZones.ToInstant(date, time, zone) > now)
        {
            errors["Date"] = "The purchase date and time cannot be in the future.";
        }
        else if (hasDate && date.Year < 1900)
        {
            errors["Date"] = "Enter a date after 1900.";
        }

        return errors.Count == 0
            ? new PurchaseValidation(new PurchaseValues(product, store, amount, date, time), errors)
            : new PurchaseValidation(null, errors);
    }

    private static string Name(string? value, string key, string label, Dictionary<string, string> errors)
    {
        var name = value?.Trim() ?? "";
        if (name.Length == 0)
        {
            errors[key] = $"Enter the {label}.";
        }
        else if (name.Length > Purchase.NameMaxLength)
        {
            errors[key] = $"The {label} can be at most {Purchase.NameMaxLength} characters.";
        }

        return name;
    }
}
