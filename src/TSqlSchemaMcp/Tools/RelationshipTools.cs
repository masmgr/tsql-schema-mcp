using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class RelationshipTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    internal const string ListRelationshipsSql = """
        -- Outgoing: this table's FK columns referencing other tables
        SELECT
            fk.name                AS ConstraintName,
            'Outgoing'             AS Direction,
            ps.name                AS FromSchema,
            pt.name                AS FromTable,
            pc.name                AS FromColumn,
            rs.name                AS ToSchema,
            rt.name                AS ToTable,
            rc.name                AS ToColumn,
            fk.delete_referential_action_desc AS DeleteRule,
            fk.update_referential_action_desc AS UpdateRule,
            fkc.constraint_column_id AS ConstraintColumnOrdinal
        FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
        INNER JOIN sys.tables pt ON fkc.parent_object_id = pt.object_id
        INNER JOIN sys.schemas ps ON pt.schema_id = ps.schema_id
        INNER JOIN sys.columns pc ON fkc.parent_object_id = pc.object_id AND fkc.parent_column_id = pc.column_id
        INNER JOIN sys.tables rt ON fkc.referenced_object_id = rt.object_id
        INNER JOIN sys.schemas rs ON rt.schema_id = rs.schema_id
        INNER JOIN sys.columns rc ON fkc.referenced_object_id = rc.object_id AND fkc.referenced_column_id = rc.column_id
        WHERE pt.name = @TableName AND ps.name = @SchemaName

        UNION ALL

        -- Incoming: other tables' FK columns referencing this table
        SELECT
            fk.name                AS ConstraintName,
            'Incoming'             AS Direction,
            ps.name                AS FromSchema,
            pt.name                AS FromTable,
            pc.name                AS FromColumn,
            rs.name                AS ToSchema,
            rt.name                AS ToTable,
            rc.name                AS ToColumn,
            fk.delete_referential_action_desc AS DeleteRule,
            fk.update_referential_action_desc AS UpdateRule,
            fkc.constraint_column_id AS ConstraintColumnOrdinal
        FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
        INNER JOIN sys.tables pt ON fkc.parent_object_id = pt.object_id
        INNER JOIN sys.schemas ps ON pt.schema_id = ps.schema_id
        INNER JOIN sys.columns pc ON fkc.parent_object_id = pc.object_id AND fkc.parent_column_id = pc.column_id
        INNER JOIN sys.tables rt ON fkc.referenced_object_id = rt.object_id
        INNER JOIN sys.schemas rs ON rt.schema_id = rs.schema_id
        INNER JOIN sys.columns rc ON fkc.referenced_object_id = rc.object_id AND fkc.referenced_column_id = rc.column_id
        WHERE rt.name = @TableName AND rs.name = @SchemaName

        ORDER BY Direction, ConstraintName, ConstraintColumnOrdinal
        """;

    [McpServerTool(Name = "list_relationships", ReadOnly = true),
     Description("Get all foreign key relationships for a specific table, both outgoing (this table references another) and incoming (another table references this table). Returns constraint names, column mappings, and cascade rules. Use count_relationships to get a database-wide overview instead.")]
    public static async Task<string> ListRelationships(
        DatabaseConnectionFactory dbFactory,
        [Description("Table name, optionally schema-qualified (e.g., 'Orders' or 'dbo.Orders').")]
        string table,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        if (!TableTools.TryParseTableName(table, out var schemaName, out var tableName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<RelationshipInfo>(ListRelationshipsSql, new { SchemaName = schemaName, TableName = tableName });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }

    internal const string CountRelationshipsSql = """
        SELECT
            s.name AS SchemaName,
            t.name AS TableName,
            ISNULL(outgoing.cnt, 0) AS OutgoingCount,
            ISNULL(incoming.cnt, 0) AS IncomingCount,
            ISNULL(outgoing.cnt, 0) + ISNULL(incoming.cnt, 0) AS TotalCount
        FROM sys.tables t
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        LEFT JOIN (
            SELECT fk.parent_object_id, COUNT(DISTINCT fk.object_id) AS cnt
            FROM sys.foreign_keys fk
            GROUP BY fk.parent_object_id
        ) outgoing ON t.object_id = outgoing.parent_object_id
        LEFT JOIN (
            SELECT fk.referenced_object_id, COUNT(DISTINCT fk.object_id) AS cnt
            FROM sys.foreign_keys fk
            GROUP BY fk.referenced_object_id
        ) incoming ON t.object_id = incoming.referenced_object_id
        WHERE (@Schema IS NULL OR s.name = @Schema)
          AND (@Keyword IS NULL OR t.name LIKE '%' + @Keyword + '%')
          AND (@MinCount IS NULL OR ISNULL(outgoing.cnt, 0) + ISNULL(incoming.cnt, 0) >= @MinCount)
        ORDER BY IncomingCount DESC, TotalCount DESC, SchemaName, TableName
        """;

    [McpServerTool(Name = "count_relationships", ReadOnly = true),
     Description("Count foreign key relationships per table across the database. Returns outgoing, incoming, and total FK counts per table, sorted by incoming count descending. Use this to identify hub/central tables or understand the overall schema topology. Use list_relationships for detailed FK column mappings of a specific table.")]
    public static async Task<string> CountRelationships(
        DatabaseConnectionFactory dbFactory,
        [Description("Optional schema name to filter by (e.g., 'dbo', 'sales'). Matching behavior follows the database collation.")]
        string? schema = null,
        [Description("Optional keyword to search in table names. Partial match using database collation rules.")]
        string? keyword = null,
        [Description("Optional minimum total relationship count to include a table (e.g., 1 to exclude isolated tables).")]
        int? minCount = null,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<RelationshipCount>(
            CountRelationshipsSql, new { Schema = schema, Keyword = keyword, MinCount = minCount });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }
}
