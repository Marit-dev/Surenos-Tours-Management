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

    public void Update(string firstName, string lastName, string phone, string licenseNumber, Guid? actorId = null)
    {
        var first = Guard.Text(firstName, 100, nameof(firstName));
        var last = Guard.Text(lastName, 100, nameof(lastName));
        var telephone = Guard.Text(phone, 30, nameof(phone));
        var license = Guard.Text(licenseNumber, 50, nameof(licenseNumber));
        MarkUpdated(actorId);
        FirstName = first; LastName = last; Phone = telephone; LicenseNumber = license;
    }

    public void Activate(Guid? actorId = null)
    {
        MarkUpdated(actorId);
        IsActive = true;
    }

    public void Deactivate(Guid? actorId = null)
    {
        MarkUpdated(actorId);
        IsActive = false;
    }
}
