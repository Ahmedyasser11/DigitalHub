using System.Text.Json;
using Elastic.Clients.Elasticsearch;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace DigitalHub.Infrastructure.Auditing;

/// <summary>Consumes audit messages from RabbitMQ and indexes them into Elasticsearch.</summary>
internal sealed class ElasticsearchAuditIndexerConsumer(
    ElasticsearchClient elasticClient,
    IRabbitMqConnectionProvider connectionProvider,
    IOptions<RabbitMqOptions> rabbitOptions,
    IOptions<ElasticsearchOptions> elasticsearchOptions,
    ILogger<ElasticsearchAuditIndexerConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var rabbit = rabbitOptions.Value;
        var indexName = elasticsearchOptions.Value.IndexName;

        await AuditIndexBootstrap.EnsureIndexAsync(elasticClient, indexName, stoppingToken);

        var connection = connectionProvider.GetConnection();
        using var channel = connection.CreateModel();
        channel.ExchangeDeclare(rabbit.AuditExchange, ExchangeType.Direct, durable: true);
        channel.QueueDeclare(rabbit.AuditQueue, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(rabbit.AuditQueue, rabbit.AuditExchange, rabbit.RoutingKey);
        channel.BasicQos(0, prefetchCount: 10, global: false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, args) =>
        {
            try
            {
                var msg = JsonSerializer.Deserialize<AuditLogQueueMessage>(args.Body.Span, JsonOptions);
                if (msg is null)
                {
                    channel.BasicAck(args.DeliveryTag, multiple: false);
                    return;
                }

                var doc = new AuditLogEsDocument
                {
                    Id = msg.Id,
                    UserId = msg.UserId,
                    Action = msg.Action,
                    EntityName = msg.EntityName,
                    EntityId = msg.EntityId,
                    CreatedAt = msg.CreatedAt,
                    Metadata = msg.Metadata
                };

                var indexResponse = await elasticClient.IndexAsync(
                    doc,
                    i => i.Index(indexName).Id(msg.Id.ToString("D")),
                    stoppingToken);

                if (!indexResponse.IsValidResponse)
                {
                    throw new InvalidOperationException(
                        indexResponse.ElasticsearchServerError?.Error?.Reason ?? indexResponse.DebugInformation);
                }

                channel.BasicAck(args.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to index audit log from RabbitMQ; message will be requeued.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // ignore
                }

                channel.BasicNack(args.DeliveryTag, multiple: false, requeue: true);
            }
        };

        channel.BasicConsume(rabbit.AuditQueue, autoAck: false, consumer);
        logger.LogInformation("Elasticsearch audit indexer consuming queue {Queue}", rabbit.AuditQueue);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // shutdown
        }
    }
}
