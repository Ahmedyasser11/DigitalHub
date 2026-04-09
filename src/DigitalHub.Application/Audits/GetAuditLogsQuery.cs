using DigitalHub.Application.Abstractions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalHub.Application.Audits;

public sealed record GetAuditLogsQuery(
    int Take = 100,
    Guid? UserId = null,
    string? Action = null,
    string? EntityName = null,
    Guid? EntityId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null) : IRequest<IReadOnlyList<AuditLogDto>>;

public sealed record AuditLogDto(
    Guid Id,
    Guid UserId,
    string Action,
    string EntityName,
    Guid EntityId,
    DateTime CreatedAt,
    string? Metadata);

public sealed class GetAuditLogsQueryHandler(IApplicationDbContext db, IAuditLogSearchReader searchReader)
    : IRequestHandler<GetAuditLogsQuery, IReadOnlyList<AuditLogDto>>
{
    public async Task<IReadOnlyList<AuditLogDto>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var fromElastic = await searchReader.TrySearchAsync(request, cancellationToken);
        if (fromElastic is not null)
            return fromElastic;

        return await QueryDatabaseAsync(db, request, cancellationToken);
    }

    internal static async Task<IReadOnlyList<AuditLogDto>> QueryDatabaseAsync(
        IApplicationDbContext db,
        GetAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var take = Math.Clamp(request.Take, 1, 500);
        var q = db.AuditLogs.AsNoTracking();

        if (request.UserId is { } userId)
            q = q.Where(a => a.UserId == userId);

        if (!string.IsNullOrWhiteSpace(request.Action))
        {
            var action = request.Action.Trim();
            q = q.Where(a => a.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(request.EntityName))
        {
            var entityName = request.EntityName.Trim();
            q = q.Where(a => a.EntityName == entityName);
        }

        if (request.EntityId is { } entityId)
            q = q.Where(a => a.EntityId == entityId);

        if (request.FromUtc is { } fromUtc)
            q = q.Where(a => a.CreatedAt >= fromUtc);

        if (request.ToUtc is { } toUtc)
            q = q.Where(a => a.CreatedAt <= toUtc);

        return await q
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .Select(a => new AuditLogDto(
                a.Id,
                a.UserId,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.CreatedAt,
                a.Metadata))
            .ToListAsync(cancellationToken);
    }
}
