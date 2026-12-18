using Microsoft.AspNetCore.Authorization;

namespace BeadyWork.Web.Auth;

public static class Policies
{
    public const string Role = "app-user";
    /// <summary>Signed in with access to the application. The default for every page.</summary>
    public const string AppUser = "AppUser";
    /// <summary>Signed in, with or without access.</summary>
    public const string SignedIn = "SignedIn";

    public static void AddAppAuthorization(this IServiceCollection services)
    {
        var appUser = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireClaim("roles", Role).Build();
        services.AddAuthorizationBuilder()
            .AddPolicy(AppUser, appUser)
            .AddPolicy(SignedIn, p => p.RequireAuthenticatedUser())
            .SetFallbackPolicy(appUser);
    }
}
