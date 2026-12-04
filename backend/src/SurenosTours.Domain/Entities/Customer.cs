using SurenosTours.Domain.Common;

namespace SurenosTours.Domain.Entities;

public sealed class Customer : AuditableEntity
{
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Phone { get; private set; } = null!;
    public string? Email { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Customer() { }

    public Customer(string firstName, string lastName, string phone, string? email = null, Guid? actorId = null) : base(actorId)
    {
        FirstName = Guard.Text(firstName, 100, nameof(firstName));
        LastName = Guard.Text(lastName, 100, nameof(lastName));
        Phone = Guard.Text(phone, 30, nameof(phone));
        Email = email is null ? null : Guard.Text(email, 254, nameof(email));
    }

    public void Update(string firstName, string lastName, string phone, string? email, Guid? actorId = null)
    {
        var first = Guard.Text(firstName, 100, nameof(firstName));
        var last = Guard.Text(lastName, 100, nameof(lastName));
        var telephone = Guard.Text(phone, 30, nameof(phone));
        var address = email is null ? null : Guard.Text(email, 254, nameof(email));
        MarkUpdated(actorId);
        FirstName = first; LastName = last; Phone = telephone; Email = address;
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
