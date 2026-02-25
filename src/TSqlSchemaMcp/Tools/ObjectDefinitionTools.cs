using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class ObjectDefinitionTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    internal const string GetObjectDefinitionSql = """
        SELECT
            s.name           AS SchemaName,
            o.name           AS ObjectName,
            CASE o.type
                WHEN 'V'  THEN 'VIEW'
                WHEN 'P'  THEN 'PROCEDURE'
                WHEN 'FN' THEN 'SCALAR_FUNCTION'
                WHEN 'IF' THEN 'INLINE_TABLE_VALUED_FUNCTION'
                WHEN 'TF' THEN 'TABLE_VALUED_FUNCTION'
                WHEN 'TR' THEN 'TRIGGER'
            END              AS ObjectType,
            m.definition     AS [Definition]
        FROM sys.sql_modules m
        INNER JOIN sys.objects o ON m.object_id = o.object_id
        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
        WHERE o.name = @ObjectName
          AND s.name = @SchemaName
          AND o.type IN ('V', 'P', 'FN', 'IF', 'TF', 'TR')
        """;

    [McpServerTool(Name = "get_object_definition", ReadOnly = true),
     Description("Get the SQL definition of any programmable object (view, stored procedure, function, or trigger) by name. Returns the object type and full CREATE statement. Use this when you only need the source code without metadata or dependencies. For richer metadata, use describe_view, describe_procedure, describe_function, or describe_trigger instead.")]
    public static async Task<string> GetObjectDefinition(
        DatabaseConnectionFactory dbFactory,
        [Description("Object name, optionally schema-qualified (e.g., 'MyView' or 'dbo.MyProcedure' or 'sales.CalculateTotal').")]
        string name,
        [Description("Optional maximum number of lines to return from the definition. When the definition exceeds this limit, a 'truncated' field indicates the total line count.")]
        int? maxLines = null)
    {
        if (!TableTools.TryParseTableName(name, out var schemaName, out var objectName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var result = await connection.SafeQueryFirstOrDefaultAsync<ObjectDefinitionInfo>(
            GetObjectDefinitionSql, new { SchemaName = schemaName, ObjectName = objectName });

        if (result is null)
            return JsonSerializer.Serialize(
                new { error = $"Programmable object '{name}' not found. Supported types: VIEW, PROCEDURE, FUNCTION, TRIGGER." },
                JsonOptions);

        if (maxLines is > 0 && result.Definition is not null)
        {
            var (definition, totalLines, isTruncated) = DefinitionTruncator.Truncate(result.Definition, maxLines.Value);
            if (isTruncated)
            {
                return JsonSerializer.Serialize(new
                {
                    result.SchemaName,
                    result.ObjectName,
                    result.ObjectType,
                    Definition = definition,
                    Truncated = true,
                    TotalLines = totalLines,
                    ReturnedLines = maxLines.Value
                }, JsonOptions);
            }
        }

        return JsonSerializer.Serialize(result, JsonOptions);
    }
}
