namespace TSqlSchemaMcp.Models;

public class FunctionDetailResult
{
    public string SchemaName { get; set; } = "";
    public string FunctionName { get; set; } = "";
    public string FunctionType { get; set; } = "";
    public string ReturnType { get; set; } = "";
    public string? Description { get; set; }
    public List<ParameterInfo> Parameters { get; set; } = new();
    public List<FunctionColumnInfo>? Columns { get; set; }
    public List<ReferencedObject> Dependencies { get; set; } = new();
}
