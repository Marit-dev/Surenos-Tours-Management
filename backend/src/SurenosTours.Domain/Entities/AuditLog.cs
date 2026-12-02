using SurenosTours.Domain.Common;

namespace SurenosTours.Domain.Entities;

public sealed class AuditLog
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; private set; } = DateTimeOffset.UtcNow;
    public Guid? ActorUserId { get; private set; }
    public string EventType { get; private set; } = null!;
    public string EntityType { get; private set; } = null!;
    public Guid EntityId { get; private set; }
    public string Description { get; private set; } = null!;

    private AuditLog() { }

    // Callers must provide a summary without credentials or sensitive payloads.
    public AuditLog(string eventType, string entityType, Guid entityId, string description, Guid? actorUserId = null)
    {
        EventType = Guard.Text(eventType, 100, nameof(eventType));
        EntityType = Guard.Text(entityType, 100, nameof(entityType));
        EntityId = Guard.Id(entityId, nameof(entityId));
        Description = Guard.Text(description, 2000, nameof(description));
        ActorUserId = Guard.OptionalId(actorUserId, nameof(actorUserId));
    }
}
