using DigitalHub.Application.Audits;

namespace DigitalHub.Infrastructure.Auditing;

internal sealed class NullAuditLogSearchReader : IAuditLogSearchReader
{
    public Task<IReadOnlyList<AuditLogDto>?> TrySearchAsync(GetAuditLogsQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AuditLogDto>?>(null);
}
