namespace DigitalHub.Infrastructure.Auditing;

/// <summary>Payload published after SQL persistence for asynchronous Elasticsearch indexing.</summary>
public sealed record AuditLogQueueMessage(
    Guid Id,
    Guid UserId,
    string Action,
    string EntityName,
    Guid EntityId,
    DateTime CreatedAt,
    string? Metadata);
