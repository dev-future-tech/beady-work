using System.Net;
using ImageMagick;

namespace BeadyWork.IntegrationTests.Infrastructure;

public static class PurchaseActions
{
    public static Dictionary<string, string> Form(
        string product = "Milk", string store = "Corner Shop", string amount = "3.50",
        string date = "2026-12-17", string time = "09:00") => new()
        {
            ["ProductName"] = product,
            ["StoreName"] = store,
            ["Amount"] = amount,
            ["Date"] = date,
            ["Time"] = time,
        };

    /// <summary>Records a purchase and returns its ID.</summary>
    public static async Task<Guid> RecordAsync(this HttpClient client, Dictionary<string, string> form, Upload? photo = null)
    {
        var response = await client.SubmitAsync("/purchases/new", form, photo);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var day = await client.GetDocumentAsync($"/?date={form["Date"]}");
        var row = day.QuerySelectorAll("[data-purchase]")
            .Last(r => r.QuerySelector("[data-product]")!.TextContent.Trim() == form["ProductName"]);
        return Guid.Parse(row.GetAttribute("data-purchase")!);
    }

    public static async Task<List<string>> ProductsOnAsync(this HttpClient client, string date) =>
        (await client.GetDocumentAsync($"/?date={date}")).QuerySelectorAll("[data-product]").Select(e => e.TextContent.Trim()).ToList();

    public static async Task<string> DayTotalAsync(this HttpClient client, string date) =>
        (await client.GetDocumentAsync($"/?date={date}")).Text("[data-total]");

    public static byte[] Image(MagickFormat format = MagickFormat.Jpeg, bool withLocation = false)
    {
        using var image = new MagickImage(MagickColors.Teal, 40, 30);
        if (withLocation)
        {
            var exif = new ExifProfile();
            exif.SetValue(ExifTag.GPSLatitudeRef, "S");
            exif.SetValue(ExifTag.GPSLatitude, [new Rational(33u, 1u), new Rational(52u, 1u), new Rational(0u, 1u)]);
            image.SetProfile(exif);
            image.Comment = "secret place";
        }

        return image.ToByteArray(format);
    }
}
