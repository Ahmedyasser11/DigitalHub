using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace DigitalHub.Infrastructure.Auditing;

public sealed class RabbitMqConnectionProvider(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqConnectionProvider> logger) : IRabbitMqConnectionProvider
{
    private readonly object _gate = new();
    private IConnection? _connection;

    public IConnection GetConnection()
    {
        lock (_gate)
        {
            if (_connection is { IsOpen: true })
                return _connection;

            _connection?.Dispose();
            _connection = ConnectWithRetry();
            return _connection;
        }
    }

    private IConnection ConnectWithRetry()
    {
        var o = options.Value;
        var factory = new ConnectionFactory
        {
            HostName = o.HostName,
            Port = o.Port,
            UserName = o.UserName,
            Password = o.Password,
            VirtualHost = string.IsNullOrWhiteSpace(o.VirtualHost) ? "/" : o.VirtualHost,
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
            RequestedConnectionTimeout = TimeSpan.FromSeconds(60)
        };

        const string clientName = "digitalhub-api";
        var maxAttempts = o.MaxConnectionAttempts is > 0 ? o.MaxConnectionAttempts.Value : 180;
        Exception? last = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                var conn = factory.CreateConnection(clientName);
                logger.LogInformation("Connected to RabbitMQ at {Host}:{Port} (attempt {Attempt})", o.HostName, o.Port, attempt);
                return conn;
            }
            catch (Exception ex)
            {
                last = ex;
                logger.LogWarning(
                    ex,
                    "RabbitMQ connection failed (attempt {Attempt}/{Max}); retrying in 2s. Host={Host}, Port={Port}",
                    attempt,
                    maxAttempts,
                    o.HostName,
                    o.Port);
                Thread.Sleep(TimeSpan.FromSeconds(2));
            }
        }

        throw new InvalidOperationException(
            $"Could not connect to RabbitMQ at {o.HostName}:{o.Port} after {maxAttempts} attempts (~{maxAttempts * 2}s).",
            last);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            try
            {
                _connection?.Dispose();
            }
            finally
            {
                _connection = null;
            }
        }
    }
}
