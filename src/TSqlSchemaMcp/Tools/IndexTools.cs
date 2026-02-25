using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class IndexTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerTool(Name = "list_indexes", ReadOnly = true),
     Description("Get all indexes on a table: key columns, included columns, uniqueness, type (clustered/nonclustered), and filter expression. Use this for query performance analysis. For a quick primary key and clustered index summary, describe_table is more compact.")]
    public static async Task<string> ListIndexes(
        DatabaseConnectionFactory dbFactory,
        [Description("Table name, optionally schema-qualified (e.g., 'Orders' or 'dbo.Orders').")]
        string table,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        if (!TableTools.TryParseTableName(table, out var schemaName, out var tableName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        const string sql = """
            SELECT
                i.name AS IndexName,
                i.type_desc AS IndexType,
                i.is_unique AS IsUnique,
                i.is_primary_key AS IsPrimaryKey,
                STUFF((
                    SELECT ', ' + c.name +
                        CASE WHEN ic2.is_descending_key = 1 THEN ' DESC' ELSE '' END
                    FROM sys.index_columns ic2
                    INNER JOIN sys.columns c ON ic2.object_id = c.object_id AND ic2.column_id = c.column_id
                    WHERE ic2.object_id = i.object_id
                      AND ic2.index_id = i.index_id
                      AND ic2.is_included_column = 0
                    ORDER BY ic2.key_ordinal
                    FOR XML PATH(''), TYPE
                ).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS KeyColumns,
                ISNULL(STUFF((
                    SELECT ', ' + c.name
                    FROM sys.index_columns ic2
                    INNER JOIN sys.columns c ON ic2.object_id = c.object_id AND ic2.column_id = c.column_id
                    WHERE ic2.object_id = i.object_id
                      AND ic2.index_id = i.index_id
                      AND ic2.is_included_column = 1
                    ORDER BY ic2.index_column_id
                    FOR XML PATH(''), TYPE
                ).value('.', 'NVARCHAR(MAX)'), 1, 2, ''), '') AS IncludedColumns,
                i.filter_definition AS FilterDefinition
            FROM sys.indexes i
            INNER JOIN sys.tables t ON i.object_id = t.object_id
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.name = @TableName
              AND s.name = @SchemaName
              AND i.type > 0 -- exclude heaps (type 0)
            ORDER BY i.is_primary_key DESC, i.name
            """;

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<IndexInfo>(sql, new { SchemaName = schemaName, TableName = tableName });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }
}
