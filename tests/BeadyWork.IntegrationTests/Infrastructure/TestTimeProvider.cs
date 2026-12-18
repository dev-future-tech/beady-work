namespace BeadyWork.IntegrationTests.Infrastructure;

public sealed class TestTimeProvider : TimeProvider
{
    /// <summary>Thursday 17 December 2026, 10:30 UTC.</summary>
    public DateTimeOffset Now { get; set; } = new(2026, 12, 17, 10, 30, 0, TimeSpan.Zero);

    /// <summary>Ticks forward a millisecond per reading, so records made in turn keep their order.</summary>
    public override DateTimeOffset GetUtcNow() => Now = Now.AddMilliseconds(1);
}
