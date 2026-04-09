using System.Threading.Channels;
using DigitalHub.Application.Auditing;

namespace DigitalHub.Infrastructure.Auditing;

public sealed class AuditEventChannel : IAuditEventPublisher
{
    private readonly Channel<AuditEvent> _channel = Channel.CreateUnbounded<AuditEvent>(new UnboundedChannelOptions
    {
        SingleReader = true,
        SingleWriter = false
    });

    public ChannelReader<AuditEvent> Reader => _channel.Reader;

    public ValueTask PublishAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(auditEvent, cancellationToken);
}
