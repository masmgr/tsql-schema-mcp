using System.ComponentModel;
using System.Text.Json;
using Dapper;
using ModelContextProtocol.Server;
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
     Description("Get all foreign key relationships for a table, both outgoing (this table references another) and incoming (another table references this table).")]
    public static async Task<string> ListRelationships(
        DatabaseConnectionFactory dbFactory,
        [Description("Table name, optionally schema-qualified (e.g., 'Orders' or 'dbo.Orders').")]
        string table)
    {
        if (!TableTools.TryParseTableName(table, out var schemaName, out var tableName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var results = await connection.QueryAsync<RelationshipInfo>(ListRelationshipsSql, new { SchemaName = schemaName, TableName = tableName });
        return JsonSerializer.Serialize(results, JsonOptions);
    }
}
