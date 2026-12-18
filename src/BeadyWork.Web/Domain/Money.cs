using System.Globalization;

namespace BeadyWork.Web.Domain;

public static class Money
{
    public const decimal Maximum = 1_000_000_000m;

    private static readonly HashSet<string> NoDecimals =
        ["BIF", "CLP", "DJF", "GNF", "ISK", "JPY", "KMF", "KRW", "PYG", "RWF", "UGX", "UYI", "VND", "VUV", "XAF", "XOF", "XPF"];

    private static readonly HashSet<string> ThreeDecimals = ["BHD", "IQD", "JOD", "KWD", "LYD", "OMR", "TND"];

    public static int Decimals(string currency) =>
        NoDecimals.Contains(currency) ? 0 : ThreeDecimals.Contains(currency) ? 3 : 2;

    public static bool TryParse(string? text, out decimal amount) =>
        decimal.TryParse(
            text,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
            CultureInfo.InvariantCulture,
            out amount);

    public static bool HasAllowedDecimals(decimal amount, string currency) =>
        decimal.Round(amount, Decimals(currency)) == amount;

    /// <summary>The number only, as typed into a form field.</summary>
    public static string Number(decimal amount, string currency) =>
        amount.ToString("F" + Decimals(currency), CultureInfo.InvariantCulture);

    public static string Format(decimal amount, string currency) =>
        $"{amount.ToString("N" + Decimals(currency), CultureInfo.InvariantCulture)} {currency}";
}
