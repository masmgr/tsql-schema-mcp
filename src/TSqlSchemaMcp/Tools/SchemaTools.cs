using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class SchemaTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerTool(Name = "list_schemas", ReadOnly = true),
     Description("List all schemas in the database, optionally filtered by keyword. Returns schema name and owner. Use this to discover available schemas before filtering list_tables or other tools by schema name.")]
    public static async Task<string> ListSchemas(
        DatabaseConnectionFactory dbFactory,
        [Description("Optional keyword to search in schema names. Partial match using database collation rules.")]
        string? keyword = null,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        const string sql = """
            SELECT
                s.name           AS SchemaName,
                dp.name          AS SchemaOwner
            FROM sys.schemas s
            INNER JOIN sys.database_principals dp ON s.principal_id = dp.principal_id
            WHERE s.schema_id < 16384 -- exclude system schemas (IDs 16384+ are system-reserved)
              AND s.name NOT IN ('sys', 'INFORMATION_SCHEMA', 'guest')
              AND (@Keyword IS NULL OR s.name LIKE '%' + @Keyword + '%')
            ORDER BY s.name
            """;

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<SchemaInfo>(sql, new { Keyword = keyword });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }
}
