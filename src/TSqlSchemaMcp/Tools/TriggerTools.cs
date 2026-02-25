using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class TriggerTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    internal const string ListTriggersSql = """
        SELECT
            tr.name          AS TriggerName,
            s.name           AS SchemaName,
            t.name           AS TableName,
            CASE
                WHEN tr.is_instead_of_trigger = 1 THEN 'INSTEAD OF'
                ELSE 'AFTER'
            END              AS TriggerType,
            STUFF(
                CASE WHEN OBJECTPROPERTY(tr.object_id, 'ExecIsInsertTrigger') = 1 THEN ', INSERT' ELSE '' END
              + CASE WHEN OBJECTPROPERTY(tr.object_id, 'ExecIsUpdateTrigger') = 1 THEN ', UPDATE' ELSE '' END
              + CASE WHEN OBJECTPROPERTY(tr.object_id, 'ExecIsDeleteTrigger') = 1 THEN ', DELETE' ELSE '' END,
              1, 2, '')      AS Events,
            CAST(CASE WHEN tr.is_disabled = 0 THEN 1 ELSE 0 END AS BIT) AS IsEnabled
        FROM sys.triggers tr
        INNER JOIN sys.tables t ON tr.parent_id = t.object_id
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        WHERE tr.parent_class = 1
          AND (@SchemaName IS NULL OR s.name = @SchemaName)
          AND (@TableName IS NULL OR t.name = @TableName)
          AND (@Keyword IS NULL OR tr.name LIKE '%' + @Keyword + '%')
        ORDER BY s.name, t.name, tr.name
        """;

    internal const string DescribeTriggerSql = """
        SELECT
            tr.name          AS TriggerName,
            s.name           AS SchemaName,
            t.name           AS TableName,
            CASE
                WHEN tr.is_instead_of_trigger = 1 THEN 'INSTEAD OF'
                ELSE 'AFTER'
            END              AS TriggerType,
            STUFF(
                CASE WHEN OBJECTPROPERTY(tr.object_id, 'ExecIsInsertTrigger') = 1 THEN ', INSERT' ELSE '' END
              + CASE WHEN OBJECTPROPERTY(tr.object_id, 'ExecIsUpdateTrigger') = 1 THEN ', UPDATE' ELSE '' END
              + CASE WHEN OBJECTPROPERTY(tr.object_id, 'ExecIsDeleteTrigger') = 1 THEN ', DELETE' ELSE '' END,
              1, 2, '')      AS Events,
            CAST(CASE WHEN tr.is_disabled = 0 THEN 1 ELSE 0 END AS BIT) AS IsEnabled,
            m.definition     AS [Definition]
        FROM sys.triggers tr
        INNER JOIN sys.tables t ON tr.parent_id = t.object_id
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        LEFT JOIN sys.sql_modules m ON tr.object_id = m.object_id
        WHERE tr.parent_class = 1
          AND tr.name = @TriggerName
          AND s.name = @SchemaName
        """;

    [McpServerTool(Name = "list_triggers", ReadOnly = true),
     Description("List DML triggers in the database. Optionally filter by table, schema, and/or keyword. Returns trigger name, parent table, type (AFTER/INSTEAD OF), events (INSERT/UPDATE/DELETE), and enabled status. Use describe_trigger for the full SQL definition.")]
    public static async Task<string> ListTriggers(
        DatabaseConnectionFactory dbFactory,
        [Description("Optional table name, optionally schema-qualified (e.g., 'Orders' or 'dbo.Orders'). When provided, lists only triggers on that table.")]
        string? table = null,
        [Description("Optional keyword to search in trigger names. Partial match using database collation rules.")]
        string? keyword = null,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        string? schemaName = null;
        string? tableName = null;

        if (table is not null)
        {
            if (!TableTools.TryParseTableName(table, out var parsedSchema, out var parsedTable, out var error))
                return JsonSerializer.Serialize(new { error }, JsonOptions);

            schemaName = parsedSchema;
            tableName = parsedTable;
        }

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<TriggerInfo>(
            ListTriggersSql, new { SchemaName = schemaName, TableName = tableName, Keyword = keyword });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }

    [McpServerTool(Name = "describe_trigger", ReadOnly = true),
     Description("Get the SQL definition, metadata, and referenced objects (dependencies) of a DML trigger. Returns type, events, enabled status, and full CREATE TRIGGER statement. Use maxLines to limit large definitions.")]
    public static async Task<string> DescribeTrigger(
        DatabaseConnectionFactory dbFactory,
        [Description("Trigger name, optionally schema-qualified (e.g., 'trg_Orders_Insert' or 'dbo.trg_Orders_Insert'). The schema refers to the parent table's schema.")]
        string trigger,
        [Description("Optional maximum number of lines to return from the definition. When the definition exceeds this limit, a 'truncated' field indicates the total line count.")]
        int? maxLines = null)
    {
        if (!TableTools.TryParseTableName(trigger, out var schemaName, out var triggerName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var result = await connection.SafeQueryFirstOrDefaultAsync<TriggerDetailInfo>(
            DescribeTriggerSql, new { SchemaName = schemaName, TriggerName = triggerName });

        if (result is null)
            return JsonSerializer.Serialize(new { error = $"Trigger '{trigger}' not found." }, JsonOptions);

        var dependencies = await connection.SafeQueryAsync<ReferencedObject>(
            DependencySql.ReferencedObjectsSql, new { SchemaName = schemaName, ObjectName = triggerName });
        result.Dependencies = dependencies.ToList();

        if (maxLines is > 0 && result.Definition is not null)
        {
            var (definition, totalLines, isTruncated) = DefinitionTruncator.Truncate(result.Definition, maxLines.Value);
            if (isTruncated)
            {
                return JsonSerializer.Serialize(new
                {
                    result.TriggerName,
                    result.SchemaName,
                    result.TableName,
                    result.TriggerType,
                    result.Events,
                    result.IsEnabled,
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
