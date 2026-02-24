using System.ComponentModel;
using System.Text.Json;
using Dapper;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class ViewTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    internal const string DescribeViewSql = """
        SELECT
            s.name           AS SchemaName,
            v.name           AS ViewName,
            v.create_date    AS CreateDate,
            v.modify_date    AS ModifyDate,
            CAST(CASE WHEN OBJECTPROPERTY(v.object_id, 'IsSchemaBound') = 1 THEN 1 ELSE 0 END AS BIT)
                             AS IsSchemabound,
            m.definition     AS [Definition]
        FROM sys.views v
        INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
        LEFT JOIN sys.sql_modules m ON v.object_id = m.object_id
        WHERE v.name = @ViewName
          AND s.name = @SchemaName
        """;

    [McpServerTool(Name = "describe_view", ReadOnly = true),
     Description("Get the SQL definition and metadata of a view. Use describe_table or describe_columns for column information.")]
    public static async Task<string> DescribeView(
        DatabaseConnectionFactory dbFactory,
        [Description("View name, optionally schema-qualified (e.g., 'ActiveProducts' or 'dbo.ActiveProducts').")]
        string view)
    {
        if (!TableTools.TryParseTableName(view, out var schemaName, out var viewName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var result = await connection.QueryFirstOrDefaultAsync<ViewDefinitionInfo>(
            DescribeViewSql, new { SchemaName = schemaName, ViewName = viewName });

        if (result is null)
            return JsonSerializer.Serialize(new { error = $"View '{view}' not found." }, JsonOptions);

        return JsonSerializer.Serialize(result, JsonOptions);
    }
}
