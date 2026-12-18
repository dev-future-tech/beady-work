using System.Net;
using BeadyWork.IntegrationTests.Infrastructure;

namespace BeadyWork.IntegrationTests.Auth;

[Collection("app")]
public sealed class AccessTests(Containers containers) : IDisposable
{
    private readonly AppFactory _app = new(containers);

    public void Dispose() => _app.Dispose();

    [Theory]
    [InlineData("/")]
    [InlineData("/purchases/new")]
    [InlineData("/reports/daily")]
    [InlineData("/account/denied")]
    public async Task Anonymous_requests_are_sent_to_sign_in(string url)
    {
        var response = await _app.Anonymous().GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("https://idp.test/auth", response.Headers.Location!.ToString());
        Assert.Contains("code_challenge_method=S256", response.Headers.Location.Query);
    }

    [Fact]
    public async Task A_user_without_the_role_sees_an_explanation_and_no_data()
    {
        var client = _app.SignedIn(roles: "");

        var refused = await client.GetAsync("/");
        var denied = await client.GetDocumentAsync("/account/denied");

        Assert.Equal(HttpStatusCode.Redirect, refused.StatusCode);
        Assert.Contains("/account/denied", refused.Headers.Location!.ToString());
        Assert.Contains("not been given access", denied.Body!.TextContent);
        Assert.Empty(denied.QuerySelectorAll("[data-purchase]"));
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    [InlineData("/account/signed-out")]
    public async Task Health_and_signed_out_are_anonymous(string url) =>
        Assert.Equal(HttpStatusCode.OK, (await _app.Anonymous().GetAsync(url)).StatusCode);

    [Fact]
    public async Task A_post_without_an_anti_forgery_token_is_rejected()
    {
        var response = await _app.SignedIn().PostFormAsync("/purchases/new", PurchaseActions.Form());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Pages_are_not_cached_and_carry_security_headers()
    {
        var response = await _app.SignedIn().GetAsync("/");

        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Sign_out_goes_to_the_identity_provider()
    {
        var client = _app.SignedIn();
        var page = await client.GetDocumentAsync("/");
        var token = page.Value("__RequestVerificationToken");

        var response = await client.PostFormAsync("/account/signout", new() { ["__RequestVerificationToken"] = token });

        Assert.StartsWith("https://idp.test/logout", response.Headers.Location!.ToString());
    }
}
