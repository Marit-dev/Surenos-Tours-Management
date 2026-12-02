namespace SurenosTours.Domain.Common;

public abstract class AuditableEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedByUserId { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    protected AuditableEntity() { }
    protected AuditableEntity(Guid? actorId) =>
        CreatedByUserId = Guard.OptionalId(actorId, nameof(actorId));

    protected void MarkUpdated(Guid? actorId)
    {
        UpdatedByUserId = Guard.OptionalId(actorId, nameof(actorId));
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
