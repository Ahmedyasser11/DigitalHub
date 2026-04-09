namespace DigitalHub.Infrastructure.Auditing;

public sealed class NoOpRabbitMqAuditPublisher : IRabbitMqAuditPublisher
{
    public void TryPublish(AuditLogQueueMessage message)
    {
    }
}
