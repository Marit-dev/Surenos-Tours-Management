using SurenosTours.Application.Reporting;
using Xunit;

namespace SurenosTours.UnitTests;

public sealed class ReportingTests
{
    [Fact]
    public void Period_defaults_to_the_current_dominican_month()
    {
        var p = ReportingQueries.Period(null, null, new DateOnly(2031, 2, 14))!;
        Assert.Equal((new DateOnly(2031, 2, 1), new DateOnly(2031, 2, 28)), (p.From, p.To));
        var onlyFrom = ReportingQueries.Period(new DateOnly(2031, 1, 15), null, new DateOnly(2031, 2, 14))!;
        Assert.Equal(new DateOnly(2031, 2, 14), onlyFrom.To);
        var onlyTo = ReportingQueries.Period(null, new DateOnly(2031, 3, 20), new DateOnly(2031, 2, 14))!;
        Assert.Equal(new DateOnly(2031, 3, 1), onlyTo.From);
    }

    [Fact]
    public void Period_is_a_half_open_utc_interval_of_dominican_calendar_days()
    {
        var p = ReportingQueries.Period(new DateOnly(2031, 3, 1), new DateOnly(2031, 3, 31), new DateOnly(2031, 3, 5))!;
        Assert.Equal(DateTimeOffset.Parse("2031-03-01T04:00:00Z"), p.Start);
        Assert.Equal(DateTimeOffset.Parse("2031-04-01T04:00:00Z"), p.End);
        Assert.Equal(TimeSpan.Zero, p.Start.Offset);
        Assert.Equal(-4, ReportingQueries.ZoneOffsetHours);
    }

    [Theory]
    [InlineData("2031-03-31", "2031-03-01")]
    [InlineData("1999-12-31", "2000-01-31")]
    [InlineData("2028-01-01", "2031-01-02")]
    [InlineData("9999-12-31", "9999-12-31")]
    public void Period_rejects_reversed_out_of_range_or_too_long_intervals(string from, string to) =>
        Assert.Null(ReportingQueries.Period(DateOnly.Parse(from), DateOnly.Parse(to), new DateOnly(2031, 1, 1)));

    [Fact]
    public void Period_rejects_extreme_single_bounds_without_overflow()
    {
        Assert.Null(ReportingQueries.Period(DateOnly.MaxValue, null, new DateOnly(2031, 1, 1)));
        Assert.Null(ReportingQueries.Period(null, DateOnly.MaxValue, new DateOnly(2031, 1, 1)));
    }

    [Theory]
    [InlineData("2031-03-01", "2031-03-01", ReportGranularity.Day)]
    [InlineData("2031-01-01", "2031-03-03", ReportGranularity.Day)]
    [InlineData("2031-01-01", "2031-03-04", ReportGranularity.Month)]
    [InlineData("2031-01-01", "2031-12-31", ReportGranularity.Month)]
    public void Series_use_daily_buckets_up_to_62_days(string from, string to, ReportGranularity expected) =>
        Assert.Equal(expected, ReportingQueries.GranularityOf(ReportingQueries.Period(DateOnly.Parse(from), DateOnly.Parse(to), DateOnly.Parse(from))!));
}
