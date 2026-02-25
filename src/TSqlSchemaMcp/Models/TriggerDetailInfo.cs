namespace TSqlSchemaMcp.Models;

public class TriggerDetailInfo
{
    public string TriggerName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string TriggerType { get; set; } = "";
    public string Events { get; set; } = "";
    public bool IsEnabled { get; set; }
    public string? Definition { get; set; }
    public List<ReferencedObject> Dependencies { get; set; } = new();
}
