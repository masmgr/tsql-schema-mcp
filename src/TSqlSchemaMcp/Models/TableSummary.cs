namespace TSqlSchemaMcp.Models;

public class TableSummary
{
    public List<ColumnSummary> Columns { get; set; } = new();
    public List<string>? PrimaryKey { get; set; }
    public KeyInfo? ClusteredIndex { get; set; }
    public List<KeyInfo> UniqueConstraints { get; set; } = new();
}
