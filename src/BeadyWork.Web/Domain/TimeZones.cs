namespace BeadyWork.Web.Domain;

public static class TimeZones
{
    /// <summary>Returns the zone for an IANA ID, or null if the text is not one.</summary>
    public static TimeZoneInfo? Find(string? id) =>
        !string.IsNullOrWhiteSpace(id) && id.Length <= 64
        && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) && zone.HasIanaId
            ? zone
            : null;

    /// <summary>Local date and time, to the minute, in the given zone.</summary>
    public static (DateOnly Date, TimeOnly Time) LocalNow(TimeZoneInfo zone, DateTimeOffset now)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        return (DateOnly.FromDateTime(local), new TimeOnly(local.Hour, local.Minute));
    }

    public static DateTimeOffset ToInstant(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);

        // A time skipped by daylight saving is read as the same moment after the clocks moved.
        if (zone.IsInvalidTime(local))
        {
            local = local.AddHours(1);
        }

        // A repeated time is read as the earlier of the two, which has the larger offset.
        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);

        return new DateTimeOffset(local, offset);
    }
}
