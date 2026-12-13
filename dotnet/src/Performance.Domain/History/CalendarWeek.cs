namespace Performance.Domain.History;

/// <summary>The calendar week (Monday 00:00 to the next Monday 00:00) in the user's time zone.</summary>
public static class CalendarWeek
{
    /// <summary>Start of the week containing <paramref name="now"/>: Monday at local midnight.</summary>
    public static DateTimeOffset Start(DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone);
        var sinceMonday = ((int)local.DayOfWeek + 6) % 7;
        var monday = local.Date.AddDays(-sinceMonday);
        return new DateTimeOffset(monday, zone.GetUtcOffset(monday));
    }

    /// <summary>True when <paramref name="moment"/> is from Monday of the current week up to <paramref name="now"/>.</summary>
    public static bool Contains(DateTimeOffset moment, DateTimeOffset now, TimeZoneInfo zone) =>
        moment <= now && moment >= Start(now, zone);
}
