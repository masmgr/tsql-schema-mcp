namespace TSqlSchemaMcp.Models;

public class ColumnSummary
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public bool IsNullable { get; set; }
}
