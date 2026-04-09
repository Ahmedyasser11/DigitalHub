using DigitalHub.Domain.Entities;
using DigitalHub.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DigitalHub.Infrastructure.Auditing;

public sealed class AuditPersistenceWorker(
    AuditEventChannel channel,
    IServiceScopeFactory scopeFactory,
    IRabbitMqAuditPublisher rabbitPublisher,
    ILogger<AuditPersistenceWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var evt in channel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                var id = Guid.NewGuid();
                var log = new AuditLog
                {
                    Id = id,
                    UserId = evt.UserId,
                    Action = evt.Action,
                    EntityName = evt.EntityName,
                    EntityId = evt.EntityId,
                    CreatedAt = evt.Timestamp,
                    Metadata = evt.Metadata
                };

                db.AuditLogs.Add(log);
                await db.SaveChangesAsync(stoppingToken);

                rabbitPublisher.TryPublish(new AuditLogQueueMessage(
                    log.Id,
                    log.UserId,
                    log.Action,
                    log.EntityName,
                    log.EntityId,
                    log.CreatedAt,
                    log.Metadata));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Audit write failed for user {UserId}, action {Action}", evt.UserId, evt.Action);
            }
        }
    }
}
