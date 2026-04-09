using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace DigitalHub.Infrastructure.Auditing;

public sealed class RabbitMqAuditLogPublisher(
    IRabbitMqConnectionProvider connectionProvider,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqAuditLogPublisher> logger) : IRabbitMqAuditPublisher
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly object _gate = new();
    private bool _topologyDeclared;

    public void TryPublish(AuditLogQueueMessage message)
    {
        try
        {
            var o = options.Value;
            using var channel = connectionProvider.GetConnection().CreateModel();
            lock (_gate)
            {
                if (!_topologyDeclared)
                {
                    channel.ExchangeDeclare(o.AuditExchange, ExchangeType.Direct, durable: true);
                    channel.QueueDeclare(o.AuditQueue, durable: true, exclusive: false, autoDelete: false);
                    channel.QueueBind(o.AuditQueue, o.AuditExchange, o.RoutingKey);
                    _topologyDeclared = true;
                }
            }

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, JsonOptions));
            channel.BasicPublish(
                exchange: o.AuditExchange,
                routingKey: o.RoutingKey,
                basicProperties: null,
                body: body);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to publish audit log {AuditId} to RabbitMQ", message.Id);
        }
    }
}
