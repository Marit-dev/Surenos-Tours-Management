using SurenosTours.Application.Transport;
using SurenosTours.Domain.Entities;
using SurenosTours.Domain.Enums;
using Xunit;

namespace SurenosTours.UnitTests;

public sealed class TransportServiceTests
{
    private static readonly DateTimeOffset Departure = DateTimeOffset.Parse("2030-01-01T10:00:00-04:00");
    private static TransportService Service(bool round = false)
    {
        var s = new TransportService("TEST-SERVICE", Guid.NewGuid(), round ? TripType.RoundTrip : TripType.OneWay, 2, 100, Currency.DOP, "Origen", "Destino", Departure, Departure.AddHours(1));
        if (round) s.AddLeg(LegType.Return, "Destino", "Origen", Departure.AddHours(2), Departure.AddHours(3));
        foreach (var leg in s.Legs) leg.Assign(new Driver("Prueba", "Conductor", "000", "TEST"), new Vehicle("TEST", "Prueba", 2));
        return s;
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void Full_lifecycle_preserves_price_utc_and_round_trip_order(bool round)
    {
        var s = Service(round); s.Confirm();
        Assert.Equal(ServiceStatus.Confirmed, s.Status); Assert.All(s.Legs, l => Assert.Equal(TimeSpan.Zero, l.DepartureAt.Offset));
        var outbound = s.Legs.Single(x => x.LegType == LegType.Outbound);
        if (round) Assert.Throws<InvalidOperationException>(() => s.StartLeg(s.Legs.Single(x => x.LegType == LegType.Return).Id));
        s.StartLeg(outbound.Id); s.CompleteLeg(outbound.Id);
        Assert.Equal(round ? ServiceStatus.InProgress : ServiceStatus.Completed, s.Status);
        if (round) { var back = s.Legs.Single(x => x.LegType == LegType.Return); s.StartLeg(back.Id); s.CompleteLeg(back.Id); }
        Assert.Equal(ServiceStatus.Completed, s.Status); Assert.Equal(100m, s.AgreedAmount);
        Assert.Throws<InvalidOperationException>(() => s.Cancel());
    }
    [Fact]
    public void Pending_and_confirmed_can_cancel_but_not_started()
    {
        var pending = Service(); pending.Cancel(); Assert.All(pending.Legs, l => Assert.Equal(ServiceLegStatus.Cancelled, l.Status));
        Assert.Throws<InvalidOperationException>(() => pending.Confirm());
        var confirmed = Service(); confirmed.Confirm(); confirmed.Cancel(); Assert.Equal(ServiceStatus.Cancelled, confirmed.Status);
        var running = Service(); Assert.Throws<InvalidOperationException>(() => running.StartLeg(running.Legs.Single().Id));
        running.Confirm(); Assert.Throws<InvalidOperationException>(() => running.CompleteLeg(running.Legs.Single().Id));
        running.StartLeg(running.Legs.Single().Id); Assert.Throws<InvalidOperationException>(() => running.Cancel());
    }
    [Theory] [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)]
    public void Invalid_itineraries_are_rejected(int mode)
    {
        var outbound = new LegSchedule(LegType.Outbound, "Origen", "Destino", Departure, Departure.AddHours(1));
        var back = new LegSchedule(LegType.Return, "Destino", "Origen", Departure.AddMinutes(1), Departure.AddHours(2));
        IReadOnlyCollection<LegSchedule> legs = mode switch { 0 => [], 1 => [outbound, outbound], 2 => [outbound, back], 3 => [outbound with { Origin = " " }, back], _ => [outbound with { ArrivalAt = Departure }, back] };
        Assert.ThrowsAny<ArgumentException>(() => TransportService.ValidateItinerary(TripType.RoundTrip, legs));
    }
    [Fact]
    public void Draft_type_changes_retain_retired_return_history_without_deletion()
    {
        var s = Service(true); var back = s.Legs.Single(x => x.LegType == LegType.Return);
        s.Revise(s.CustomerId, TripType.OneWay, 1, 200, Currency.USD, [new(LegType.Outbound, "A", "B", Departure, Departure.AddHours(1))]);
        Assert.Single(s.Itinerary()); Assert.Equal(2, s.Legs.Count); Assert.Equal(ServiceLegStatus.Cancelled, back.Status);
        s.Confirm(); s.StartLeg(s.Itinerary().Single().Id); s.CompleteLeg(s.Itinerary().Single().Id); Assert.Equal(ServiceStatus.Completed, s.Status);
    }
    [Theory] [InlineData("2030-01-01T10:00:00", false)] [InlineData("2030-01-01", false)] [InlineData("2030-01-01T10:00:00Z", true)] [InlineData("2030-01-01T10:00:00-04:00", true)]
    public void Timestamp_requires_an_explicit_offset(string value, bool valid) => Assert.Equal(valid, TransportServices.TryInstant(value, out _));
    [Theory] [InlineData(0)] [InlineData(-1)] [InlineData(1.001)]
    public void Request_rejects_invalid_money(decimal amount)
    {
        Assert.NotNull(TransportServices.Validate(new(Guid.NewGuid(), TripType.OneWay, 1, amount, Currency.DOP, [new(LegType.Outbound, "A", "B", Departure, Departure.AddHours(1))])));
    }
    [Fact]
    public void Incomplete_assignment_and_invalid_versions_are_rejected()
    {
        var s = new TransportService("TEST", Guid.NewGuid(), TripType.OneWay, 1, 100, Currency.USD, "A", "B", Departure, Departure.AddHours(1));
        Assert.Throws<InvalidOperationException>(() => s.Confirm()); Assert.False(TransportServices.ValidVersion(null)); Assert.False(TransportServices.ValidVersion("invalid")); Assert.True(TransportServices.ValidVersion(Convert.ToBase64String(new byte[8])));
    }
}
