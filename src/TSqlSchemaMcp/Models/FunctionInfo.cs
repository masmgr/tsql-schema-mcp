namespace TSqlSchemaMcp.Models;

public class FunctionInfo
{
    public string SchemaName { get; set; } = "";
    public string FunctionName { get; set; } = "";
    public string FunctionType { get; set; } = "";
    public string ReturnType { get; set; } = "";
    public DateTime CreateDate { get; set; }
    public DateTime ModifyDate { get; set; }
    public string? Description { get; set; }
}
