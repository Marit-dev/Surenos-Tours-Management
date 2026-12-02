using SurenosTours.Domain.Common;

namespace SurenosTours.Domain.Entities;

public sealed class ExpenseCategory : AuditableEntity
{
    public string Name { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    private ExpenseCategory() { }

    public ExpenseCategory(string name, Guid? actorId = null) : base(actorId) =>
        Name = Guard.Text(name, 100, nameof(name));

    public void Deactivate(Guid? actorId = null)
    {
        MarkUpdated(actorId);
        IsActive = false;
    }
}
