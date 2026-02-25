using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class ColumnSearchTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerTool(Name = "search_columns", ReadOnly = true),
     Description("Search for columns across all tables by name keyword. Use this to find which tables contain a specific column pattern (e.g., 'Email', 'Price', 'CustomerID'). Returns schema, table, column name, data type, and description for each match.")]
    public static async Task<string> SearchColumns(
        DatabaseConnectionFactory dbFactory,
        [Description("Keyword to search for in column names. Partial match using database collation rules (e.g., 'customer' may find 'CustomerID', 'CustomerName', etc.).")]
        string keyword,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return JsonSerializer.Serialize(new { error = "Keyword is required." }, JsonOptions);

        string normalizedKeyword = keyword.Trim();

        const string sql = """
            SELECT
                s.name AS SchemaName,
                t.name AS TableName,
                c.name AS ColumnName,
                CASE
                    WHEN tp.name IN ('nvarchar','nchar','varchar','char','binary','varbinary')
                        THEN tp.name + '(' + CASE WHEN c.max_length = -1 THEN 'max'
                             WHEN tp.name IN ('nvarchar','nchar') THEN CAST(c.max_length/2 AS VARCHAR)
                             ELSE CAST(c.max_length AS VARCHAR) END + ')'
                    WHEN tp.name IN ('decimal','numeric')
                        THEN tp.name + '(' + CAST(c.[precision] AS VARCHAR) + ',' + CAST(c.scale AS VARCHAR) + ')'
                    WHEN tp.name IN ('datetime2','datetimeoffset','time')
                        THEN tp.name + '(' + CAST(c.scale AS VARCHAR) + ')'
                    ELSE tp.name
                END AS DataType,
                c.is_nullable AS IsNullable,
                CAST(ep.value AS NVARCHAR(4000)) AS [Description]
            FROM sys.columns c
            INNER JOIN sys.types tp ON c.user_type_id = tp.user_type_id
            INNER JOIN sys.tables t ON c.object_id = t.object_id
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            LEFT JOIN sys.extended_properties ep
                ON ep.major_id = c.object_id AND ep.minor_id = c.column_id
                AND ep.class = 1 AND ep.name = 'MS_Description'
            WHERE c.name LIKE '%' + @Keyword + '%'
            ORDER BY s.name, t.name, c.column_id
            """;

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<ColumnSearchResult>(sql, new { Keyword = normalizedKeyword });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }
}
