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
}
