using System.Net;
using BeadyWork.IntegrationTests.Infrastructure;
using BeadyWork.Web.Data;
using BeadyWork.Web.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BeadyWork.IntegrationTests.Purchases;

[Collection("app")]
public sealed class EditDeleteTests(Containers containers) : IDisposable
{
    private readonly AppFactory _app = new(containers);

    public void Dispose() => _app.Dispose();

    private async Task<string?> ObjectKeyAsync(Guid purchase)
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Photos.Where(p => p.PurchaseId == purchase).Select(p => p.ObjectKey).SingleOrDefaultAsync();
    }

    private async Task<bool> StoredAsync(string key)
    {
        using var s3 = containers.CreateS3();
        var found = await s3.ListObjectsV2Async(new() { BucketName = Containers.Bucket, Prefix = key });
        return found.S3Objects?.Count > 0;
    }

    private async Task RunDeletionsAsync()
    {
        using var scope = _app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ObjectDeletions>().ProcessDueAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Editing_the_amount_and_date_updates_both_days()
    {
        var client = _app.SignedIn();
        var id = await client.RecordAsync(PurchaseActions.Form());

        var response = await client.SubmitAsync($"/purchases/{id}/edit", new() { ["Amount"] = "9.00", ["Date"] = "2026-12-14" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("0.00 AUD", await client.DayTotalAsync("2026-12-17"));
        Assert.Equal("9.00 AUD", await client.DayTotalAsync("2026-12-14"));
    }

    [Fact]
    public async Task Delete_asks_first_and_then_removes()
    {
        var client = _app.SignedIn();
        var id = await client.RecordAsync(PurchaseActions.Form());

        await client.GetDocumentAsync($"/purchases/{id}/delete");
        Assert.Single(await client.ProductsOnAsync("2026-12-17"));
        await client.SubmitAsync($"/purchases/{id}/delete", []);

        Assert.Empty(await client.ProductsOnAsync("2026-12-17"));
    }

    [Fact]
    public async Task A_concurrent_edit_asks_the_user_to_reload()
    {
        var client = _app.SignedIn();
        var id = await client.RecordAsync(PurchaseActions.Form());
        var stale = (await client.GetDocumentAsync($"/purchases/{id}/edit")).Value("Version");
        await client.SubmitAsync($"/purchases/{id}/edit", new() { ["Amount"] = "5.00" });

        var response = await client.SubmitAsync($"/purchases/{id}/edit", new() { ["Amount"] = "6.00", ["Version"] = stale });

        Assert.Contains("Reload", (await response.DocumentAsync()).Body!.TextContent);
        Assert.Equal("5.00 AUD", await client.DayTotalAsync("2026-12-17"));
    }

    [Fact]
    public async Task Replacing_removing_and_deleting_clean_up_stored_photos()
    {
        var client = _app.SignedIn();
        var id = await client.RecordAsync(PurchaseActions.Form(), new Upload(PurchaseActions.Image()));
        var first = (await ObjectKeyAsync(id))!;

        await client.SubmitAsync($"/purchases/{id}/edit", [], new Upload(PurchaseActions.Image()));
        var second = (await ObjectKeyAsync(id))!;
        await RunDeletionsAsync();
        Assert.NotEqual(first, second);
        Assert.False(await StoredAsync(first));
        Assert.True(await StoredAsync(second));

        await client.SubmitAsync($"/purchases/{id}/edit", new() { ["RemovePhoto"] = "true" });
        await RunDeletionsAsync();
        Assert.Null(await ObjectKeyAsync(id));
        Assert.False(await StoredAsync(second));

        await client.SubmitAsync($"/purchases/{id}/edit", [], new Upload(PurchaseActions.Image()));
        var third = (await ObjectKeyAsync(id))!;
        await client.SubmitAsync($"/purchases/{id}/delete", []);
        await RunDeletionsAsync();
        Assert.False(await StoredAsync(third));
    }

    [Fact]
    public async Task A_deletion_survives_a_storage_outage()
    {
        var client = _app.SignedIn();
        var id = await client.RecordAsync(PurchaseActions.Form(), new Upload(PurchaseActions.Image()));
        var key = (await ObjectKeyAsync(id))!;
        await client.SubmitAsync($"/purchases/{id}/delete", []);

        using (var down = new AppFactory(containers) { StorageUrl = "http://127.0.0.1:1" })
        {
            down.Clock.Now = _app.Clock.Now;
            using var scope = down.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ObjectDeletions>().ProcessDueAsync(CancellationToken.None);
        }

        Assert.True(await StoredAsync(key));
        _app.Clock.Now = _app.Clock.Now.AddDays(1);
        await RunDeletionsAsync();
        Assert.False(await StoredAsync(key));
    }
}
