using BeadyWork.Web.Domain;

namespace BeadyWork.UnitTests.Domain;

public class PurchaseRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 30, 45, TimeSpan.Zero);
    private static readonly TimeZoneInfo Utc = TimeZones.Find("Etc/UTC")!;

    private static PurchaseValidation Validate(
        string? product = "Milk", string? store = "Corner Shop", string? amount = "3.50",
        string? date = "2026-12-17", string? time = "10:30", string currency = "AUD", TimeZoneInfo? zone = null) =>
        PurchaseRules.Validate(new PurchaseInput(product, store, amount, date, time), currency, zone ?? Utc, Now);

    [Fact]
    public void Trims_names_and_returns_values()
    {
        var result = Validate(product: "  Milk  ", store: " Shop ");

        Assert.True(result.IsValid);
        Assert.Equal("Milk", result.Values!.ProductName);
        Assert.Equal("Shop", result.Values.StoreName);
        Assert.Equal(3.50m, result.Values.Amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Rejects_blank_names(string? name)
    {
        Assert.Contains("ProductName", Validate(product: name).Errors.Keys);
        Assert.Contains("StoreName", Validate(store: name).Errors.Keys);
    }

    [Fact]
    public void Limits_names_to_200_characters()
    {
        Assert.True(Validate(product: new string('a', 200)).IsValid);
        Assert.False(Validate(product: new string('a', 201)).IsValid);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("1,50")]
    [InlineData("1000000000.01")]
    public void Rejects_bad_amounts(string amount) => Assert.Contains("Amount", Validate(amount: amount).Errors.Keys);

    [Theory]
    [InlineData("AUD", "1.25", true)]
    [InlineData("AUD", "1.255", false)]
    [InlineData("JPY", "100", true)]
    [InlineData("JPY", "100.5", false)]
    [InlineData("KWD", "1.255", true)]
    public void Allows_decimals_according_to_currency(string currency, string amount, bool valid) =>
        Assert.Equal(valid, Validate(amount: amount, currency: currency).IsValid);

    [Fact]
    public void Rejects_a_time_in_the_future_in_the_entry_zone()
    {
        Assert.True(Validate(time: "10:30").IsValid);
        Assert.False(Validate(time: "10:31").IsValid);
        // 21:00 in Sydney (UTC+11) is 10:00 UTC, so it is in the past.
        Assert.True(Validate(time: "21:00", zone: TimeZones.Find("Australia/Sydney")).IsValid);
        // Just after midnight on the 18th in Auckland has not happened yet either way.
        Assert.False(Validate(date: "2026-12-18", time: "00:01", zone: TimeZones.Find("Pacific/Auckland")).IsValid);
    }

    [Theory]
    [InlineData("2026-10-04", "02:30")] // skipped by daylight saving in Sydney
    [InlineData("2026-04-05", "02:30")] // repeated by daylight saving in Sydney
    public void Accepts_times_around_daylight_saving_changes(string date, string time) =>
        Assert.True(Validate(date: date, time: time, zone: TimeZones.Find("Australia/Sydney")).IsValid);
}
