namespace DigitalHub.Infrastructure.Auditing;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public bool Enabled { get; set; }

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";

    public string AuditExchange { get; set; } = "digitalhub.audit";
    public string AuditQueue { get; set; } = "digitalhub.audit.elasticsearch";
    public string RoutingKey { get; set; } = "audit.log";

    /// <summary>Connection attempts before failing (default 180). Lower this in Development if RabbitMQ may be off.</summary>
    public int? MaxConnectionAttempts { get; set; }
}
