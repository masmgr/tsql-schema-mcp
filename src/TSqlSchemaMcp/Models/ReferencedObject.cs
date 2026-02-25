namespace TSqlSchemaMcp.Models;

public class ReferencedObject
{
    public string SchemaName { get; set; } = "";
    public string ObjectName { get; set; } = "";
    public string ObjectType { get; set; } = "";
}
