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

    public void SetPendingAssignment(Driver? driver, Vehicle? vehicle, Guid? actorId = null)
    {
        if (Status != ServiceLegStatus.Pending) throw new InvalidOperationException("Only pending legs can be assigned.");
        if (driver is { IsActive: false } || vehicle is { IsActive: false }) throw new InvalidOperationException("Inactive resource.");
        DriverId = driver?.Id; VehicleId = vehicle?.Id; MarkUpdated(actorId);
    }

    internal void Revise(LegSchedule schedule, Guid? actorId)
    {
        if (Status is not (ServiceLegStatus.Pending or ServiceLegStatus.Cancelled)) throw new InvalidOperationException("Only draft legs can change.");
        Origin = Guard.Text(schedule.Origin, 200, nameof(schedule.Origin));
        Destination = Guard.Text(schedule.Destination, 200, nameof(schedule.Destination));
        if (schedule.ArrivalAt <= schedule.DepartureAt) throw new ArgumentException("Invalid interval.");
        DepartureAt = schedule.DepartureAt.ToUniversalTime(); ArrivalAt = schedule.ArrivalAt.ToUniversalTime(); Status = ServiceLegStatus.Pending; MarkUpdated(actorId);
    }

    internal void Confirm(Guid? actor) { if (Status != ServiceLegStatus.Pending || DriverId is null || VehicleId is null) throw new InvalidOperationException("Incomplete assignment."); Status = ServiceLegStatus.Confirmed; MarkUpdated(actor); }
    internal void Start(Guid? actor) { if (Status != ServiceLegStatus.Confirmed) throw new InvalidOperationException("Leg must be confirmed."); Status = ServiceLegStatus.InProgress; MarkUpdated(actor); }
    internal void Complete(Guid? actor) { if (Status != ServiceLegStatus.InProgress) throw new InvalidOperationException("Leg must be in progress."); Status = ServiceLegStatus.Completed; MarkUpdated(actor); }
    internal void Cancel(Guid? actor) { if (Status is not (ServiceLegStatus.Pending or ServiceLegStatus.Confirmed)) throw new InvalidOperationException("Leg cannot be cancelled."); Status = ServiceLegStatus.Cancelled; MarkUpdated(actor); }
}

public sealed record LegSchedule(LegType LegType, string Origin, string Destination, DateTimeOffset DepartureAt, DateTimeOffset ArrivalAt);
