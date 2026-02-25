namespace TSqlSchemaMcp.Models;

public class RelationshipCount
{
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public int OutgoingCount { get; set; }
    public int IncomingCount { get; set; }
    public int TotalCount { get; set; }
}
