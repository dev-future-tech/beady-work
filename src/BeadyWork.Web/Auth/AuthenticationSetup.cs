using BeadyWork.Web.Config;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace BeadyWork.Web.Auth;

public static class AuthenticationSetup
{
    public static OidcOptions AddOidcSignIn(this WebApplicationBuilder builder)
    {
        var oidc = builder.Require<OidcOptions>(OidcOptions.Section);
        var publicUrl = builder.Require<AppOptions>(AppOptions.Section).PublicUrl.TrimEnd('/');

        builder.Services
            .AddAuthentication(o =>
            {
                o.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(o =>
            {
                o.Cookie.Name = "beady.session";
                o.Cookie.HttpOnly = true;
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.ExpireTimeSpan = TimeSpan.FromHours(8);
                o.SlidingExpiration = true;
                o.AccessDeniedPath = "/account/denied";
            })
            .AddOpenIdConnect(o =>
            {
                o.Authority = oidc.Authority;
                if (!string.IsNullOrEmpty(oidc.MetadataAddress))
                {
                    o.MetadataAddress = oidc.MetadataAddress;
                }

                o.RequireHttpsMetadata = oidc.RequireHttpsMetadata;
                o.ClientId = oidc.ClientId;
                o.ClientSecret = oidc.ClientSecret;
                o.ResponseType = OpenIdConnectResponseType.Code;
                o.ResponseMode = OpenIdConnectResponseMode.Query;
                o.UsePkce = true;
                o.CorrelationCookie.SameSite = SameSiteMode.Lax;
                o.NonceCookie.SameSite = SameSiteMode.Lax;
                o.Scope.Clear();
                o.Scope.Add("openid");
                o.Scope.Add("profile");
                o.MapInboundClaims = false;
                o.ClaimActions.Remove("iss");
                o.TokenValidationParameters.NameClaimType = "name";
                o.TokenValidationParameters.RoleClaimType = "roles";
                o.Events.OnTokenValidated = context =>
                {
                    // Only the ID token is kept, for sign-out.
                    context.Properties!.StoreTokens(
                        [new AuthenticationToken { Name = "id_token", Value = context.TokenEndpointResponse!.IdToken }]);
                    return Task.CompletedTask;
                };
                o.Events.OnRedirectToIdentityProvider = context =>
                {
                    context.ProtocolMessage.RedirectUri = publicUrl + o.CallbackPath;

                    // A save without a session is not processed. Say so once the user is back.
                    var request = context.Request;
                    if (HttpMethods.IsPost(request.Method) && request.Path.StartsWithSegments("/purchases"))
                    {
                        context.Properties.RedirectUri = $"{request.PathBase}{request.Path}?notSaved=true";
                    }

                    return Task.CompletedTask;
                };
                o.Events.OnRedirectToIdentityProviderForSignOut = context =>
                {
                    context.ProtocolMessage.PostLogoutRedirectUri = publicUrl + o.SignedOutCallbackPath;
                    return Task.CompletedTask;
                };
            });

        builder.Services.AddAppAuthorization();
        return oidc;
    }
}
