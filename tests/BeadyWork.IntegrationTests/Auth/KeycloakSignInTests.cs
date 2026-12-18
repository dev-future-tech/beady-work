using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BeadyWork.IntegrationTests.Infrastructure;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace BeadyWork.IntegrationTests.Auth;

/// <summary>Signs in and out against a real Keycloak that imports the committed realm file.</summary>
[Collection("app")]
public sealed class KeycloakSignInTests(Containers containers) : IAsyncLifetime
{
    private const string Password = "test-password";

    private readonly IContainer _keycloak = new ContainerBuilder("quay.io/keycloak/keycloak:26.7.4")
        .WithResourceMapping(
            FilePath.Of(Path.Combine(AppContext.BaseDirectory, "Fixtures", "beady-realm.json")),
            DirectoryPath.Of("/opt/keycloak/data/import/"))
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", Password)
        .WithEnvironment("BEADY_CLIENT_SECRET", "test-client-secret")
        .WithEnvironment("BEADY_APP_URL", "https://localhost")
        .WithCommand("start-dev", "--import-realm")
        .WithPortBinding(8080, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
            r => r.ForPort(8080).ForPath("/realms/beady/.well-known/openid-configuration"),
            s => s.WithTimeout(TimeSpan.FromMinutes(4))))
        .Build();

    private string Url => $"http://{_keycloak.Hostname}:{_keycloak.GetMappedPublicPort(8080)}";

    public async Task InitializeAsync()
    {
        await _keycloak.StartAsync();
        await CreateUserAsync("alice", withRole: true);
        await CreateUserAsync("carol", withRole: false);
    }

    public async Task DisposeAsync() => await _keycloak.DisposeAsync();

    [Fact]
    public async Task A_user_with_the_role_can_sign_in_and_out()
    {
        using var app = NewApp();
        var client = app.Browser();
        using var keycloak = new CookieClient();

        await SignInAsync(client, keycloak, "alice");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);

        var token = (await client.GetDocumentAsync("/")).Value("__RequestVerificationToken");
        var signOut = await client.PostFormAsync("/account/signout", new() { ["__RequestVerificationToken"] = token });
        var back = await keycloak.GetAsync(signOut.Headers.Location!);
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        var signedOut = await client.GetAsync(back.Headers.Location);

        Assert.Equal("/account/signed-out", signedOut.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task A_user_without_the_role_is_refused()
    {
        using var app = NewApp();
        var client = app.Browser();
        using var keycloak = new CookieClient();

        await SignInAsync(client, keycloak, "carol");

        Assert.Contains("/account/denied", (await client.GetAsync("/")).Headers.Location!.ToString());
    }

    // Cookie lifetimes are checked against real time, so the test clock must match it.
    private KeycloakApp NewApp()
    {
        var app = new KeycloakApp(containers, $"{Url}/realms/beady");
        app.Clock.Now = DateTimeOffset.UtcNow;
        return app;
    }

    private static async Task SignInAsync(HttpClient app, CookieClient keycloak, string username)
    {
        var challenge = await app.GetAsync("/");
        var page = await keycloak.GetAsync(challenge.Headers.Location!);
        // With pushed authorization requests Keycloak redirects once before showing the form.
        if (page.StatusCode == HttpStatusCode.Redirect)
        {
            page = await keycloak.GetAsync(page.Headers.Location!);
        }

        var login = await page.DocumentAsync();
        var form = login.QuerySelector("form#kc-form-login");
        Assert.True(form is not null, $"No login form: {page.StatusCode}");
        var action = form!.GetAttribute("action")!;

        var authorised = await keycloak.PostAsync(new Uri(action), new FormUrlEncodedContent(
            new Dictionary<string, string> { ["username"] = username, ["password"] = Password }));
        Assert.Equal(HttpStatusCode.Redirect, authorised.StatusCode);

        var callback = await app.GetAsync(authorised.Headers.Location);
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
    }

    private async Task CreateUserAsync(string username, bool withRole)
    {
        using var http = new HttpClient { BaseAddress = new Uri(Url) };
        var token = await http.PostAsync("/realms/master/protocol/openid-connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "password", ["client_id"] = "admin-cli", ["username"] = "admin", ["password"] = Password,
            }));
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", (await token.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString());

        var created = await http.PostAsJsonAsync("/admin/realms/beady/users", new
        {
            username, enabled = true, email = $"{username}@example.test", emailVerified = true,
            firstName = username, lastName = "Test",
            credentials = new[] { new { type = "password", value = Password, temporary = false } },
        });
        created.EnsureSuccessStatusCode();
        if (!withRole)
        {
            return;
        }

        var userId = created.Headers.Location!.Segments[^1];
        var clients = await http.GetFromJsonAsync<JsonElement>("/admin/realms/beady/clients?clientId=beady-web");
        var clientId = clients[0].GetProperty("id").GetString();
        var role = await http.GetFromJsonAsync<JsonElement>($"/admin/realms/beady/clients/{clientId}/roles/app-user");
        (await http.PostAsJsonAsync($"/admin/realms/beady/users/{userId}/role-mappings/clients/{clientId}", new[] { role }))
            .EnsureSuccessStatusCode();
    }

    private sealed class KeycloakApp(Containers containers, string authority) : AppFactory(containers)
    {
        protected override Dictionary<string, string?> Settings()
        {
            var settings = base.Settings();
            settings["Oidc:Authority"] = authority;
            settings["Oidc:ClientSecret"] = "test-client-secret";
            settings["Oidc:RequireHttpsMetadata"] = "false";
            settings["App:PublicUrl"] = "https://localhost";
            return settings;
        }

        // The real sign-in is under test.
        protected override void UseTestSignIn(IServiceCollection services)
        {
        }

        public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });
    }

    /// <summary>A browser-like client for Keycloak, which marks cookies Secure even over local HTTP.</summary>
    private sealed class CookieClient : IDisposable
    {
        private readonly HttpClient _http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        private readonly Dictionary<string, string> _cookies = [];

        public Task<HttpResponseMessage> GetAsync(Uri url) => SendAsync(new HttpRequestMessage(HttpMethod.Get, url));

        public Task<HttpResponseMessage> PostAsync(Uri url, HttpContent content) =>
            SendAsync(new HttpRequestMessage(HttpMethod.Post, url) { Content = content });

        public void Dispose() => _http.Dispose();

        private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
        {
            if (_cookies.Count > 0)
            {
                request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(c => $"{c.Key}={c.Value}")));
            }

            var response = await _http.SendAsync(request);
            if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                foreach (var pair in cookies.Select(c => c.Split(';')[0].Split('=', 2)))
                {
                    _cookies[pair[0]] = pair[1];
                }
            }

            return response;
        }
    }
}
