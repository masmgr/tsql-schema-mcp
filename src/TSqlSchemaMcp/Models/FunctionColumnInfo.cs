namespace TSqlSchemaMcp.Models;

public class FunctionColumnInfo
{
    public string ColumnName { get; set; } = "";
    public int OrdinalPosition { get; set; }
    public string DataType { get; set; } = "";
    public bool IsNullable { get; set; }
}
