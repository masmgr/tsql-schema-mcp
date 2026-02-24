namespace TSqlSchemaMcp.Models;

public class ObjectDefinitionInfo
{
    public string SchemaName { get; set; } = "";
    public string ObjectName { get; set; } = "";
    public string ObjectType { get; set; } = "";
    public string? Definition { get; set; }
}
