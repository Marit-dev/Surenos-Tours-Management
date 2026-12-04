using SurenosTours.Domain.Common;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Domain.Entities;

public sealed class TransportService : AuditableEntity
{
    private readonly List<ServiceLeg> _legs = [];
    public string Code { get; private set; } = null!;
    public Guid CustomerId { get; private set; }
    public TripType TripType { get; private set; }
    public ServiceStatus Status { get; private set; } = ServiceStatus.Pending;
    public int PassengerCount { get; private set; }
    public decimal AgreedAmount { get; private set; }
    public Currency Currency { get; private set; }
    public byte[] RowVersion { get; private set; } = [];
    public IReadOnlyCollection<ServiceLeg> Legs => _legs.AsReadOnly();

    private TransportService() { }

    public TransportService(string code, Guid customerId, TripType tripType, int passengerCount,
        decimal agreedAmount, Currency currency, string origin, string destination,
        DateTimeOffset departureAt, DateTimeOffset arrivalAt, Guid? actorId = null) : base(actorId)
    {
        Code = Guard.Text(code, 30, nameof(code)).ToUpperInvariant();
        CustomerId = Guard.Id(customerId, nameof(customerId));
        TripType = Guard.Defined(tripType);
        PassengerCount = Guard.Positive(passengerCount, nameof(passengerCount));
        AgreedAmount = Guard.Money(agreedAmount);
        Currency = Guard.Defined(currency);
        _legs.Add(new ServiceLeg(Id, LegType.Outbound, origin, destination, departureAt, arrivalAt, actorId));
    }

    public ServiceLeg AddLeg(LegType legType, string origin, string destination,
        DateTimeOffset departureAt, DateTimeOffset arrivalAt, Guid? actorId = null)
    {
        Guard.Defined(legType);
        if (Status != ServiceStatus.Pending)
            throw new InvalidOperationException("Only pending services can change their itinerary.");
        if (TripType == TripType.OneWay && legType != LegType.Outbound)
            throw new InvalidOperationException("One-way services only allow an outbound leg.");
        if (_legs.Count >= (TripType == TripType.OneWay ? 1 : 2) || _legs.Any(x => x.LegType == legType))
            throw new InvalidOperationException("The itinerary cannot contain duplicate or additional legs.");

        var leg = new ServiceLeg(Id, legType, origin, destination, departureAt, arrivalAt, actorId);
        MarkUpdated(actorId);
        _legs.Add(leg);
        return leg;
    }

    public static void ValidateItinerary(TripType type, IReadOnlyCollection<LegSchedule> legs)
    {
        Guard.Defined(type);
        if (legs.Count != (type == TripType.OneWay ? 1 : 2) || legs.Count(x => x.LegType == LegType.Outbound) != 1 ||
            (type == TripType.RoundTrip && legs.Count(x => x.LegType == LegType.Return) != 1)) throw new ArgumentException("Incomplete itinerary.");
        foreach (var leg in legs)
        {
            Guard.Defined(leg.LegType); Guard.Text(leg.Origin, 200, nameof(leg.Origin)); Guard.Text(leg.Destination, 200, nameof(leg.Destination));
            if (leg.ArrivalAt <= leg.DepartureAt) throw new ArgumentException("Invalid interval.");
        }
        if (type == TripType.RoundTrip && legs.Single(x => x.LegType == LegType.Return).DepartureAt < legs.Single(x => x.LegType == LegType.Outbound).ArrivalAt)
            throw new ArgumentException("Return precedes outbound arrival.");
    }

    public void Revise(Guid customerId, TripType type, int passengers, decimal amount, Currency currency, IReadOnlyCollection<LegSchedule> itinerary, Guid? actor = null)
    {
        if (Status != ServiceStatus.Pending) throw new InvalidOperationException("Only pending services can change.");
        ValidateItinerary(type, itinerary); Guard.Id(customerId, nameof(customerId)); Guard.Positive(passengers, nameof(passengers)); Guard.Money(amount); Guard.Defined(currency);
        CustomerId = customerId; TripType = type; PassengerCount = passengers; AgreedAmount = amount; Currency = currency;
        foreach (var retired in _legs.Where(x => !itinerary.Any(y => y.LegType == x.LegType) && x.Status != ServiceLegStatus.Cancelled)) retired.Cancel(actor);
        foreach (var schedule in itinerary)
        {
            var leg = _legs.SingleOrDefault(x => x.LegType == schedule.LegType);
            if (leg is null) _legs.Add(new ServiceLeg(Id, schedule.LegType, schedule.Origin, schedule.Destination, schedule.DepartureAt, schedule.ArrivalAt, actor));
            else leg.Revise(schedule, actor);
        }
        MarkUpdated(actor);
    }

    public void Confirm(Guid? actor = null)
    {
        if (Status != ServiceStatus.Pending) throw new InvalidOperationException("Service must be pending.");
        ValidateItinerary(TripType, Itinerary().Select(x => new LegSchedule(x.LegType, x.Origin, x.Destination, x.DepartureAt, x.ArrivalAt)).ToArray());
        if (Itinerary().Any(x => x.Status != ServiceLegStatus.Pending || x.DriverId is null || x.VehicleId is null)) throw new InvalidOperationException("Incomplete assignment.");
        foreach (var leg in Itinerary()) leg.Confirm(actor);
        Status = ServiceStatus.Confirmed; MarkUpdated(actor);
    }

    public void StartLeg(Guid id, Guid? actor = null)
    {
        if (Status is not (ServiceStatus.Confirmed or ServiceStatus.InProgress)) throw new InvalidOperationException("Service cannot start.");
        var leg = Itinerary().Single(x => x.Id == id);
        if (leg.LegType == LegType.Return && _legs.Single(x => x.LegType == LegType.Outbound).Status != ServiceLegStatus.Completed) throw new InvalidOperationException("Outbound must be completed first.");
        leg.Start(actor); Status = ServiceStatus.InProgress; MarkUpdated(actor);
    }

    public void CompleteLeg(Guid id, Guid? actor = null)
    {
        if (Status != ServiceStatus.InProgress) throw new InvalidOperationException("Service must be in progress.");
        Itinerary().Single(x => x.Id == id).Complete(actor);
        if (Itinerary().All(x => x.Status == ServiceLegStatus.Completed)) Status = ServiceStatus.Completed;
        MarkUpdated(actor);
    }

    public void Cancel(Guid? actor = null)
    {
        if (Status is not (ServiceStatus.Pending or ServiceStatus.Confirmed) || Itinerary().Any(x => x.Status is not (ServiceLegStatus.Pending or ServiceLegStatus.Confirmed))) throw new InvalidOperationException("Service cannot be cancelled.");
        foreach (var leg in Itinerary()) leg.Cancel(actor);
        Status = ServiceStatus.Cancelled; MarkUpdated(actor);
    }

    // Retired Return drafts are retained as Cancelled history when changing to OneWay.
    public IReadOnlyCollection<ServiceLeg> Itinerary() => _legs.Where(x => TripType == TripType.RoundTrip || x.LegType == LegType.Outbound).ToArray();
}
