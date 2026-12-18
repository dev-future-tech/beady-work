using System.Net;
using BeadyWork.IntegrationTests.Infrastructure;

namespace BeadyWork.IntegrationTests.Purchases;

[Collection("app")]
public sealed class IsolationTests(Containers containers) : IDisposable
{
    private readonly AppFactory _app = new(containers);

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Another_user_cannot_see_or_reach_a_purchase()
    {
        var owner = _app.SignedIn();
        var other = _app.SignedIn();
        var id = await owner.RecordAsync(PurchaseActions.Form(), new Upload(PurchaseActions.Image()));

        Assert.Empty(await other.ProductsOnAsync("2026-12-17"));
        foreach (var url in new[] { $"/purchases/{id}/photo", $"/purchases/new?from={id}", $"/purchases/{id}/edit", $"/purchases/{id}/delete" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/purchases/{id}/photo")).StatusCode);
    }
}
