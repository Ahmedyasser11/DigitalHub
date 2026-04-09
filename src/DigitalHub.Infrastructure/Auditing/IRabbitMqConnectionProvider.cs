using RabbitMQ.Client;

namespace DigitalHub.Infrastructure.Auditing;

/// <summary>
/// Lazily opens a shared RabbitMQ connection (with retries). Avoids connecting during DI/host startup when the broker may not be ready yet.
/// </summary>
public interface IRabbitMqConnectionProvider : IDisposable
{
    IConnection GetConnection();
}
