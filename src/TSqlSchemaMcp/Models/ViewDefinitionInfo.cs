namespace TSqlSchemaMcp.Models;

public class ViewDefinitionInfo
{
    public string SchemaName { get; set; } = "";
    public string ViewName { get; set; } = "";
    public DateTime CreateDate { get; set; }
    public DateTime ModifyDate { get; set; }
    public bool IsSchemabound { get; set; }
    public string? Definition { get; set; }
    public List<ReferencedObject> Dependencies { get; set; } = new();
}
