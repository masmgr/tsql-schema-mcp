namespace TSqlSchemaMcp.Models;

public class ProcedureDetailResult
{
    public string SchemaName { get; set; } = "";
    public string ProcedureName { get; set; } = "";
    public string? Description { get; set; }
    public List<ParameterInfo> Parameters { get; set; } = new();
    public List<ReferencedObject> Dependencies { get; set; } = new();
}
