namespace TSqlSchemaMcp.Models;

public class TriggerInfo
{
    public string TriggerName { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string TriggerType { get; set; } = "";
    public string Events { get; set; } = "";
    public bool IsEnabled { get; set; }
}
