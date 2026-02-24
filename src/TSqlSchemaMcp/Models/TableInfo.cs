namespace TSqlSchemaMcp.Models;

public class TableInfo
{
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string TableType { get; set; } = "";
    public long RowCount { get; set; }
    public string? Description { get; set; }
}
