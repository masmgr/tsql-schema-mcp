namespace TSqlSchemaMcp.Models;

public class IndexInfo
{
    public string IndexName { get; set; } = "";
    public string IndexType { get; set; } = "";
    public bool IsUnique { get; set; }
    public bool IsPrimaryKey { get; set; }
    public string KeyColumns { get; set; } = "";
    public string IncludedColumns { get; set; } = "";
    public string? FilterDefinition { get; set; }
}
