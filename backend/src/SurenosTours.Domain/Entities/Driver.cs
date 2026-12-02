using SurenosTours.Domain.Common;

namespace SurenosTours.Domain.Entities;

public sealed class Driver : AuditableEntity
{
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Phone { get; private set; } = null!;
    public string LicenseNumber { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    private Driver() { }

    public Driver(string firstName, string lastName, string phone, string licenseNumber, Guid? actorId = null) : base(actorId)
    {
        FirstName = Guard.Text(firstName, 100, nameof(firstName));
        LastName = Guard.Text(lastName, 100, nameof(lastName));
        Phone = Guard.Text(phone, 30, nameof(phone));
        LicenseNumber = Guard.Text(licenseNumber, 50, nameof(licenseNumber));
    }

    public void Deactivate(Guid? actorId = null)
    {
        MarkUpdated(actorId);
        IsActive = false;
    }
}
