using System.Net;
using BeadyWork.IntegrationTests.Infrastructure;
using ImageMagick;

namespace BeadyWork.IntegrationTests.Photos;

[Collection("app")]
public sealed class PhotoTests(Containers containers) : IDisposable
{
    private readonly AppFactory _app = new(containers);

    public void Dispose() => _app.Dispose();

    private static byte[] Heic() => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "photo-gps.heic"));

    [Theory]
    [InlineData("jpeg", "image/jpeg")]
    [InlineData("png", "image/png")]
    [InlineData("heic", "image/jpeg")]
    public async Task Accepted_photos_are_stored_without_metadata(string kind, string storedAs)
    {
        var bytes = kind switch
        {
            "jpeg" => PurchaseActions.Image(MagickFormat.Jpeg, withLocation: true),
            "png" => PurchaseActions.Image(MagickFormat.Png, withLocation: true),
            _ => Heic(),
        };
        var client = _app.SignedIn();
        var id = await client.RecordAsync(PurchaseActions.Form(), new Upload(bytes));

        var response = await client.GetAsync($"/purchases/{id}/photo");

        Assert.Equal(storedAs, response.Content.Headers.ContentType!.MediaType);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        using var stored = new MagickImage(await response.Content.ReadAsByteArrayAsync());
        Assert.Null(stored.GetExifProfile());
        Assert.Null(stored.Comment);
    }

    [Fact]
    public async Task A_photo_that_is_too_large_or_not_an_image_is_rejected_and_values_are_kept()
    {
        var client = _app.SignedIn();
        var tooLarge = new byte[(10 * 1024 * 1024) + 1];
        PurchaseActions.Image().CopyTo(tooLarge, 0);

        foreach (var (bytes, message) in new[] { (tooLarge, "10 MB"), ("not an image"u8.ToArray(), "JPEG, PNG or HEIC") })
        {
            var response = await client.SubmitAsync("/purchases/new", PurchaseActions.Form(), new Upload(bytes));
            var page = await response.DocumentAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains(message, page.Body!.TextContent);
            Assert.Contains("Save without photo", page.Body.TextContent);
            Assert.Equal("Milk", page.Value("ProductName"));
        }

        Assert.Empty(await client.ProductsOnAsync("2026-12-17"));
    }

    [Fact]
    public async Task With_storage_down_purchases_still_work()
    {
        var subject = Guid.NewGuid().ToString();
        var id = await _app.SignedIn(subject).RecordAsync(PurchaseActions.Form(), new Upload(PurchaseActions.Image()));
        using var down = new AppFactory(containers) { StorageUrl = "http://127.0.0.1:1" };
        var client = down.SignedIn(subject);

        var failed = await client.SubmitAsync("/purchases/new", PurchaseActions.Form("Eggs"), new Upload(PurchaseActions.Image()));
        Assert.Contains("could not be uploaded", (await failed.DocumentAsync()).Body!.TextContent);

        var form = PurchaseActions.Form("Eggs");
        form["Action"] = "nophoto";
        await client.SubmitAsync("/purchases/new", form, new Upload(PurchaseActions.Image()));

        Assert.Equal(["Milk", "Eggs"], await client.ProductsOnAsync("2026-12-17"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync($"/purchases/{id}/photo")).StatusCode);
    }
}
