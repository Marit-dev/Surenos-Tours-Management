using SurenosTours.Domain.Common;

namespace SurenosTours.Domain.Entities;

public sealed class Vehicle : AuditableEntity
{
    public string LicensePlate { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int Capacity { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Vehicle() { }

    public Vehicle(string licensePlate, string description, int capacity, Guid? actorId = null) : base(actorId)
    {
        LicensePlate = Guard.Text(licensePlate, 20, nameof(licensePlate)).ToUpperInvariant();
        Description = Guard.Text(description, 200, nameof(description));
        Capacity = Guard.Positive(capacity, nameof(capacity));
    }

    public void Deactivate(Guid? actorId = null)
    {
        MarkUpdated(actorId);
        IsActive = false;
    }
}
