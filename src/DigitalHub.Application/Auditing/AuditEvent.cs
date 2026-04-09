namespace DigitalHub.Application.Auditing;

public sealed record AuditEvent(
    Guid UserId,
    string Action,
    string EntityName,
    Guid EntityId,
    DateTime Timestamp,
    string? Metadata);
