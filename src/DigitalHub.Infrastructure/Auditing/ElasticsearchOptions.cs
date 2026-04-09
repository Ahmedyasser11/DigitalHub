namespace DigitalHub.Infrastructure.Auditing;

public sealed class ElasticsearchOptions
{
    public const string SectionName = "Elasticsearch";

    /// <summary>Base URI, e.g. http://localhost:9200. Empty = Elasticsearch read path disabled (SQL only).</summary>
    public string Uri { get; set; } = "";

    public string IndexName { get; set; } = "audit-logs";
}
