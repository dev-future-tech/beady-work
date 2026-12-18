using System.Net;
using BeadyWork.IntegrationTests.Infrastructure;

namespace BeadyWork.IntegrationTests.Purchases;

[Collection("app")]
public sealed class RecordPurchaseTests(Containers containers) : IDisposable
{
    private readonly AppFactory _app = new(containers);

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task The_form_defaults_to_now_in_the_users_zone()
    {
        var client = _app.SignedIn();
        client.DefaultRequestHeaders.Add("Cookie", "tz=Australia%2FSydney");

        var form = await client.GetDocumentAsync("/purchases/new");

        Assert.Equal("2026-12-17", form.Value("Date"));
        Assert.Equal("21:30", form.Value("Time"));
    }

    [Fact]
    public async Task A_purchase_is_listed_under_its_day_with_a_total()
    {
        var client = _app.SignedIn();

        await client.RecordAsync(PurchaseActions.Form(date: "2026-12-15", amount: "3.50"));
        await client.RecordAsync(PurchaseActions.Form(product: "Bread", date: "2026-12-15", amount: "4.25"));

        Assert.Equal(["Milk", "Bread"], await client.ProductsOnAsync("2026-12-15"));
        Assert.Equal("7.75 AUD", await client.DayTotalAsync("2026-12-15"));
        Assert.Empty(await client.ProductsOnAsync("2026-12-17"));
    }

    [Fact]
    public async Task Invalid_input_saves_nothing_and_keeps_what_was_typed()
    {
        var client = _app.SignedIn();

        var response = await client.SubmitAsync("/purchases/new", PurchaseActions.Form(store: " ", amount: "0", time: "23:00"));
        var page = await response.DocumentAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Milk", page.Value("ProductName"));
        Assert.Contains("Enter the store name", page.Body!.TextContent);
        Assert.Contains("greater than zero", page.Body.TextContent);
        Assert.Contains("cannot be in the future", page.Body.TextContent);
        Assert.Empty(await client.ProductsOnAsync("2026-12-17"));
    }

    [Fact]
    public async Task A_resubmitted_form_creates_one_purchase_but_identical_forms_create_two()
    {
        var client = _app.SignedIn();
        var first = await client.GetDocumentAsync("/purchases/new");
        var fields = PurchaseActions.Form();
        fields["SubmissionId"] = first.Value("SubmissionId");
        fields["__RequestVerificationToken"] = first.Value("__RequestVerificationToken");

        await client.PostFormAsync("/purchases/new", fields);
        var again = await client.PostFormAsync("/purchases/new", fields);
        Assert.Equal(HttpStatusCode.Redirect, again.StatusCode);
        Assert.Single(await client.ProductsOnAsync("2026-12-17"));

        await client.RecordAsync(PurchaseActions.Form());
        Assert.Equal(2, (await client.ProductsOnAsync("2026-12-17")).Count);
    }

    [Fact]
    public async Task A_changed_form_sent_again_after_going_back_is_saved_as_a_new_purchase()
    {
        var client = _app.SignedIn();
        var first = await client.GetDocumentAsync("/purchases/new");
        var fields = PurchaseActions.Form();
        fields["SubmissionId"] = first.Value("SubmissionId");
        fields["__RequestVerificationToken"] = first.Value("__RequestVerificationToken");
        await client.PostFormAsync("/purchases/new", fields);

        fields["ProductName"] = "Bread";
        fields["Date"] = "2026-12-16";
        fields["Action"] = "another";
        var response = await client.PostFormAsync("/purchases/new", fields);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(["Milk"], await client.ProductsOnAsync("2026-12-17"));
        Assert.Equal(["Bread"], await client.ProductsOnAsync("2026-12-16"));
    }

    [Fact]
    public async Task Save_and_add_another_carries_over_store_date_and_time_only()
    {
        var client = _app.SignedIn();
        var form = PurchaseActions.Form(date: "2026-12-16", time: "08:15");
        form["Action"] = "another";

        var response = await client.SubmitAsync("/purchases/new", form);
        var next = await client.GetDocumentAsync(response.Headers.Location!.ToString());

        Assert.Equal("Corner Shop", next.Value("StoreName"));
        Assert.Equal("2026-12-16", next.Value("Date"));
        Assert.Equal("08:15", next.Value("Time"));
        Assert.Equal("", next.Value("ProductName"));
        Assert.Equal("", next.Value("Amount"));
    }

    [Fact]
    public async Task A_save_without_a_session_stores_nothing_and_says_so_after_sign_in()
    {
        var response = await _app.Anonymous().PostFormAsync("/purchases/new", PurchaseActions.Form());

        Assert.StartsWith("https://idp.test/auth", response.Headers.Location!.ToString());
        var client = _app.SignedIn();
        var page = await client.GetDocumentAsync("/purchases/new?notSaved=true");
        Assert.Contains("was not saved", page.Body!.TextContent);
    }
}
