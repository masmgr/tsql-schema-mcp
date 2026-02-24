namespace TSqlSchemaMcp.Models;

public class ParameterInfo
{
    public string ParameterName { get; set; } = "";
    public int OrdinalPosition { get; set; }
    public string DataType { get; set; } = "";
    public bool IsOutput { get; set; }
    public bool? HasDefault { get; set; }
    public string? DefaultValue { get; set; }
    public string? Description { get; set; }
}
