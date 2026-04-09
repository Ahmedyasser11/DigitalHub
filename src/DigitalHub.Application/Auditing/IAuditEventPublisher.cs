namespace DigitalHub.Application.Auditing;

public interface IAuditEventPublisher
{
    ValueTask PublishAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
}
