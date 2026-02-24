namespace TSqlSchemaMcp.Models;

public class ColumnInfo
{
    public string ColumnName { get; set; } = "";
    public int OrdinalPosition { get; set; }
    public string DataType { get; set; } = "";
    public bool IsNullable { get; set; }
    public bool IsPrimaryKey { get; set; }
    public bool IsIdentity { get; set; }
    public bool IsComputed { get; set; }
    public string? DefaultValue { get; set; }
    public string? ComputedDefinition { get; set; }
    public string? Description { get; set; }
}
