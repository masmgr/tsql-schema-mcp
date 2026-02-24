namespace TSqlSchemaMcp.Models;

public class ColumnSearchResult
{
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string ColumnName { get; set; } = "";
    public string DataType { get; set; } = "";
    public bool IsNullable { get; set; }
    public string? Description { get; set; }
}
