namespace TSqlSchemaMcp.Models;

public class RelationshipInfo
{
    public string ConstraintName { get; set; } = "";
    public string Direction { get; set; } = "";
    public string FromSchema { get; set; } = "";
    public string FromTable { get; set; } = "";
    public string FromColumn { get; set; } = "";
    public string ToSchema { get; set; } = "";
    public string ToTable { get; set; } = "";
    public string ToColumn { get; set; } = "";
    public string DeleteRule { get; set; } = "";
    public string UpdateRule { get; set; } = "";
}
