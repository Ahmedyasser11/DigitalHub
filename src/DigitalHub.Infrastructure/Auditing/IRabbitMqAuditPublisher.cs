namespace DigitalHub.Infrastructure.Auditing;

public interface IRabbitMqAuditPublisher
{
    void TryPublish(AuditLogQueueMessage message);
}
