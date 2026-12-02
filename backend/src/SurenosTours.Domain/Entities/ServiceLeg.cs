using SurenosTours.Domain.Common;
using SurenosTours.Domain.Enums;

namespace SurenosTours.Domain.Entities;

public sealed class ServiceLeg : AuditableEntity
{
    public Guid TransportServiceId { get; private set; }
    public LegType LegType { get; private set; }
    public string Origin { get; private set; } = null!;
    public string Destination { get; private set; } = null!;
    public DateTimeOffset DepartureAt { get; private set; }
    public DateTimeOffset ArrivalAt { get; private set; }
    public Guid? DriverId { get; private set; }
    public Guid? VehicleId { get; private set; }
    public ServiceLegStatus Status { get; private set; } = ServiceLegStatus.Pending;

    private ServiceLeg() { }

    internal ServiceLeg(Guid serviceId, LegType legType, string origin, string destination,
        DateTimeOffset departureAt, DateTimeOffset arrivalAt, Guid? actorId) : base(actorId)
    {
        TransportServiceId = Guard.Id(serviceId, nameof(serviceId));
        LegType = Guard.Defined(legType);
        Origin = Guard.Text(origin, 200, nameof(origin));
        Destination = Guard.Text(destination, 200, nameof(destination));
        if (arrivalAt <= departureAt) throw new ArgumentException("Arrival must follow departure.");
        DepartureAt = departureAt.ToUniversalTime();
        ArrivalAt = arrivalAt.ToUniversalTime();
    }

    public void Assign(Driver driver, Vehicle vehicle, Guid? actorId = null)
    {
        ArgumentNullException.ThrowIfNull(driver);
        ArgumentNullException.ThrowIfNull(vehicle);
        if (Status != ServiceLegStatus.Pending)
            throw new InvalidOperationException("Only pending legs can be assigned here.");
        if (!driver.IsActive || !vehicle.IsActive)
            throw new InvalidOperationException("Assignments require an active driver and vehicle.");
        MarkUpdated(actorId);
        DriverId = driver.Id;
        VehicleId = vehicle.Id;
    }
}
