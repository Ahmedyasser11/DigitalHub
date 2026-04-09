namespace DigitalHub.Application.Audits;

/// <summary>
/// Optional Elasticsearch-backed reader. Returns null when disabled or when the cluster is unreachable.
/// </summary>
public interface IAuditLogSearchReader
{
    Task<IReadOnlyList<AuditLogDto>?> TrySearchAsync(GetAuditLogsQuery query, CancellationToken cancellationToken);
}
