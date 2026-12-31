using JetBrains.Annotations;
using Shouldly;
using Performance.Domain.History;

namespace Performance.Application.UnitTests;

[TestSubject(typeof(CalendarWeek))]
public sealed class CalendarWeekTests
{
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    [Theory]
    [InlineData("2026-09-28T08:00:00Z", "2026-09-28")] // Monday
    [InlineData("2026-10-02T12:00:00Z", "2026-09-28")] // Friday
    [InlineData("2026-10-04T20:00:00Z", "2026-09-28")] // Sunday
    [InlineData("2026-10-05T00:30:00Z", "2026-10-05")] // next Monday
    public void Start_IsTheMondayOfTheWeek(string now, string monday) =>
        CalendarWeek.Start(DateTimeOffset.Parse(now), TimeZoneInfo.Utc).Date.ShouldBe(DateTime.Parse(monday));

    [Fact]
    public void Start_UsesTheLocalDay_NotTheUtcDay()
    {
        // Sunday 4 Oct 23:30 UTC is already Monday 5 Oct 01:30 in Paris (CEST): a new week has begun.
        var now = DateTimeOffset.Parse("2026-10-04T23:30:00Z");
        CalendarWeek.Start(now, Paris).Date.ShouldBe(new DateTime(2026, 10, 5));
    }

    [Fact]
    public void Contains_ExcludesLastSundayAndTheFuture()
    {
        var now = DateTimeOffset.Parse("2026-10-02T12:00:00Z");
        CalendarWeek.Contains(DateTimeOffset.Parse("2026-09-28T00:00:00Z"), now, TimeZoneInfo.Utc).ShouldBeTrue();
        CalendarWeek.Contains(DateTimeOffset.Parse("2026-09-27T23:59:00Z"), now, TimeZoneInfo.Utc).ShouldBeFalse();
        CalendarWeek.Contains(DateTimeOffset.Parse("2026-10-03T00:00:00Z"), now, TimeZoneInfo.Utc).ShouldBeFalse();
    }
}
