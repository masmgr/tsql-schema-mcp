using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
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
     Description("Get the SQL definition, metadata, and referenced objects (dependencies) of a view. For view column information, use describe_table or describe_columns with the view name. Use maxLines to limit large definitions, or get_object_definition for a lightweight definition-only response.")]
    public static async Task<string> DescribeView(
        DatabaseConnectionFactory dbFactory,
        [Description("View name, optionally schema-qualified (e.g., 'ActiveProducts' or 'dbo.ActiveProducts').")]
        string view,
        [Description("Optional maximum number of lines to return from the definition. When the definition exceeds this limit, a 'truncated' field indicates the total line count.")]
        int? maxLines = null)
    {
        if (!TableTools.TryParseTableName(view, out var schemaName, out var viewName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var result = await connection.SafeQueryFirstOrDefaultAsync<ViewDefinitionInfo>(
            DescribeViewSql, new { SchemaName = schemaName, ViewName = viewName });

        if (result is null)
            return JsonSerializer.Serialize(new { error = $"View '{view}' not found." }, JsonOptions);

        var dependencies = await connection.SafeQueryAsync<ReferencedObject>(
            DependencySql.ReferencedObjectsSql, new { SchemaName = schemaName, ObjectName = viewName });
        result.Dependencies = dependencies.ToList();

        if (maxLines is > 0 && result.Definition is not null)
        {
            var (definition, totalLines, isTruncated) = DefinitionTruncator.Truncate(result.Definition, maxLines.Value);
            if (isTruncated)
            {
                return JsonSerializer.Serialize(new
                {
                    result.SchemaName,
                    result.ViewName,
                    result.CreateDate,
                    result.ModifyDate,
                    result.IsSchemabound,
                    Definition = definition,
                    Truncated = true,
                    TotalLines = totalLines,
                    ReturnedLines = maxLines.Value,
                    result.Dependencies
                }, JsonOptions);
            }
        }

        return JsonSerializer.Serialize(result, JsonOptions);
    }
}
