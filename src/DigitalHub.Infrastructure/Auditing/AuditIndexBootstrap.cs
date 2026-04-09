using Elastic.Clients.Elasticsearch;

namespace DigitalHub.Infrastructure.Auditing;

internal static class AuditIndexBootstrap
{
    public static async Task EnsureIndexAsync(
        ElasticsearchClient client,
        string indexName,
        CancellationToken cancellationToken)
    {
        var exists = await client.Indices.ExistsAsync(indexName, cancellationToken);
        if (exists.Exists)
            return;

        var response = await client.Indices.CreateAsync<AuditLogEsDocument>(
            indexName,
            c => c.Mappings(m => m
                .Properties(p => p
                    .Keyword(k => k.Id)
                    .Keyword(k => k.UserId)
                    .Keyword(k => k.Action)
                    .Keyword(k => k.EntityName)
                    .Keyword(k => k.EntityId)
                    .Date(d => d.CreatedAt)
                    .Text(t => t.Metadata!))),
            cancellationToken);

        if (!response.IsValidResponse)
        {
            var reason = response.ElasticsearchServerError?.Error?.Reason ?? response.DebugInformation;
            throw new InvalidOperationException($"Failed to create Elasticsearch index '{indexName}': {reason}");
        }
    }
}
