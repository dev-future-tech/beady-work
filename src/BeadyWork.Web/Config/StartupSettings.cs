using System.ComponentModel.DataAnnotations;

namespace BeadyWork.Web.Config;

public static class StartupSettings
{
    /// <summary>Binds a section and stops startup with a message naming any missing or invalid setting.</summary>
    public static T Require<T>(this WebApplicationBuilder builder, string section)
        where T : class, new()
    {
        var options = builder.Configuration.GetSection(section).Get<T>() ?? new T();
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true))
        {
            var names = results.SelectMany(r => r.MemberNames).Select(m => $"{section}__{m}");
            throw new InvalidOperationException($"Missing or invalid settings: {string.Join(", ", names)}");
        }

        builder.Services.Configure<T>(builder.Configuration.GetSection(section));
        return options;
    }

    public static string RequireConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("Database") is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException("Missing or invalid settings: ConnectionStrings__Database");
}
