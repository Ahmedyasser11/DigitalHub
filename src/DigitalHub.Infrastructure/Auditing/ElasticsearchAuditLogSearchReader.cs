using DigitalHub.Application.Audits;
using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.QueryDsl;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DigitalHub.Infrastructure.Auditing;

internal sealed class ElasticsearchAuditLogSearchReader(
    ElasticsearchClient client,
    IOptions<ElasticsearchOptions> options,
    ILogger<ElasticsearchAuditLogSearchReader> logger) : IAuditLogSearchReader
{
    public async Task<IReadOnlyList<AuditLogDto>?> TrySearchAsync(GetAuditLogsQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var take = Math.Clamp(query.Take, 1, 500);
            var index = options.Value.IndexName;
            var filters = new List<Query>();

            if (query.UserId is { } userId)
                filters.Add(new TermQuery(new Field("userId")) { Value = userId.ToString("D") });

            if (!string.IsNullOrWhiteSpace(query.Action))
                filters.Add(new TermQuery(new Field("action")) { Value = query.Action.Trim() });

            if (!string.IsNullOrWhiteSpace(query.EntityName))
                filters.Add(new TermQuery(new Field("entityName")) { Value = query.EntityName.Trim() });

            if (query.EntityId is { } entityId)
                filters.Add(new TermQuery(new Field("entityId")) { Value = entityId.ToString("D") });

            if (query.FromUtc is { } fromUtc || query.ToUtc is { } toUtc)
            {
                filters.Add(new DateRangeQuery(new Field("createdAt"))
                {
                    Gte = query.FromUtc,
                    Lte = query.ToUtc
                });
            }

            var response = await client.SearchAsync<AuditLogEsDocument>(
                s =>
                {
                    s.Index(index);
                    s.Size(take);
                    s.Sort(so => so.Field(new Field("createdAt"), fs => fs.Order(SortOrder.Desc)));
                    if (filters.Count == 0)
                        s.Query(q => q.MatchAll(m => { }));
                    else
                        s.Query(q => q.Bool(b => b.Filter(filters.ToArray())));
                },
                cancellationToken);

            if (!response.IsValidResponse)
            {
                logger.LogDebug(
                    "Elasticsearch search invalid response: {Debug}",
                    response.ElasticsearchServerError?.Error?.Reason ?? response.DebugInformation);
                return null;
            }

            if (response.Hits.Count == 0)
            {
                logger.LogDebug("Elasticsearch returned no audit hits; using database (index may be empty or still catching up).");
                return null;
            }

            return response.Hits
                .Select(h => h.Source)
                .Where(d => d is not null)
                .Select(d => new AuditLogDto(
                    d!.Id,
                    d.UserId,
                    d.Action,
                    d.EntityName,
                    d.EntityId,
                    d.CreatedAt,
                    d.Metadata))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogInformation(ex, "Elasticsearch audit search failed; using database fallback.");
            return null;
        }
    }
}
