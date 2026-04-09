namespace DigitalHub.Infrastructure.Auditing;

/// <summary>Elasticsearch source document for audit logs (same shape as queue message / SQL row).</summary>
public sealed class AuditLogEsDocument
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public Guid EntityId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Metadata { get; set; }
}
