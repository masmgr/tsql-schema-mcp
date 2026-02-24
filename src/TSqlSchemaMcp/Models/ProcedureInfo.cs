namespace TSqlSchemaMcp.Models;

public class ProcedureInfo
{
    public string SchemaName { get; set; } = "";
    public string ProcedureName { get; set; } = "";
    public DateTime CreateDate { get; set; }
    public DateTime ModifyDate { get; set; }
    public string? Description { get; set; }
}
