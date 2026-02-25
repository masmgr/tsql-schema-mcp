using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class TableTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    internal const string ListTablesSql = """
        SELECT
            s.name           AS SchemaName,
            t.name           AS TableName,
            'BASE TABLE'     AS TableType,
            p.[RowCount]     AS [RowCount],
            CAST(ep.value AS NVARCHAR(4000)) AS [Description]
        FROM sys.tables t
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        LEFT JOIN (
            SELECT object_id, SUM(rows) AS [RowCount]
            FROM sys.partitions
            WHERE index_id IN (0, 1)
            GROUP BY object_id
        ) p ON t.object_id = p.object_id
        LEFT JOIN sys.extended_properties ep
            ON ep.major_id = t.object_id AND ep.minor_id = 0
            AND ep.class = 1 AND ep.name = 'MS_Description'
        WHERE (@Schema IS NULL OR s.name = @Schema)
          AND (@Keyword IS NULL OR t.name LIKE '%' + @Keyword + '%')

        UNION ALL

        SELECT
            s.name           AS SchemaName,
            v.name           AS TableName,
            'VIEW'           AS TableType,
            0                AS [RowCount],
            CAST(ep.value AS NVARCHAR(4000)) AS [Description]
        FROM sys.views v
        INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
        LEFT JOIN sys.extended_properties ep
            ON ep.major_id = v.object_id AND ep.minor_id = 0
            AND ep.class = 1 AND ep.name = 'MS_Description'
        WHERE (@Schema IS NULL OR s.name = @Schema)
          AND (@Keyword IS NULL OR v.name LIKE '%' + @Keyword + '%')

        ORDER BY SchemaName, TableName
        """;

    [McpServerTool(Name = "list_tables", ReadOnly = true),
     Description("List tables and views in the database, optionally filtered by schema name and/or keyword. Returns schema, name, type (BASE TABLE or VIEW), row count, and description. Start here to discover available tables before using describe_table or describe_columns.")]
    public static async Task<string> ListTables(
        DatabaseConnectionFactory dbFactory,
        [Description("Optional schema name to filter by (e.g., 'dbo', 'sales'). Matching behavior follows the database collation.")]
        string? schema = null,
        [Description("Optional keyword to search in table names. Partial match using database collation rules.")]
        string? keyword = null,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<TableInfo>(ListTablesSql, new { Schema = schema, Keyword = keyword });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }

    internal const string DescribeTableColumnsSql = """
        SELECT
            c.name AS Name,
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
            END AS Type,
            c.is_nullable AS IsNullable
        FROM sys.columns c
        INNER JOIN sys.types tp ON c.user_type_id = tp.user_type_id
        INNER JOIN sys.objects o ON c.object_id = o.object_id
        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
        WHERE o.name = @TableName
          AND s.name = @SchemaName
          AND o.type IN ('U', 'V')
        ORDER BY c.column_id
        """;

    internal const string DescribeTableConstraintsSql = """
        SELECT
            i.name AS IndexName,
            i.type AS IndexType,
            i.is_primary_key AS IsPrimaryKey,
            CAST(CASE WHEN i.is_unique = 1 AND i.is_primary_key = 0 THEN 1 ELSE 0 END AS BIT)
                AS IsUniqueConstraint,
            c.name AS ColumnName,
            ic.key_ordinal AS KeyOrdinal
        FROM sys.indexes i
        INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
        INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
        INNER JOIN sys.tables t ON i.object_id = t.object_id
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        WHERE t.name = @TableName
          AND s.name = @SchemaName
          AND ic.is_included_column = 0
          AND (i.is_primary_key = 1 OR i.type = 1 OR i.is_unique = 1)
        ORDER BY i.is_primary_key DESC, i.type, i.name, ic.key_ordinal
        """;

    internal const string DescribeColumnsSql = """
        SELECT
            c.name AS ColumnName,
            c.column_id AS OrdinalPosition,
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
            CAST(CASE WHEN pk.column_id IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS IsPrimaryKey,
            c.is_identity AS IsIdentity,
            c.is_computed AS IsComputed,
            dc.definition AS DefaultValue,
            cc.definition AS ComputedDefinition,
            CAST(ep.value AS NVARCHAR(4000)) AS [Description]
        FROM sys.columns c
        INNER JOIN sys.types tp ON c.user_type_id = tp.user_type_id
        INNER JOIN sys.objects o ON c.object_id = o.object_id
        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
        LEFT JOIN (
            SELECT ic.object_id, ic.column_id
            FROM sys.index_columns ic
            INNER JOIN sys.indexes i ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            WHERE i.is_primary_key = 1
        ) pk ON c.object_id = pk.object_id AND c.column_id = pk.column_id
        LEFT JOIN sys.default_constraints dc ON c.default_object_id = dc.object_id
        LEFT JOIN sys.computed_columns cc ON c.object_id = cc.object_id AND c.column_id = cc.column_id
        LEFT JOIN sys.extended_properties ep
            ON ep.major_id = c.object_id AND ep.minor_id = c.column_id
            AND ep.class = 1 AND ep.name = 'MS_Description'
        WHERE o.name = @TableName
          AND s.name = @SchemaName
          AND o.type IN ('U', 'V')
        ORDER BY c.column_id
        """;

    [McpServerTool(Name = "describe_table", ReadOnly = true),
     Description("Get a compact table summary for SQL query writing: column names/types/nullability, primary key, clustered index, and unique constraints. Prefer this when writing JOINs or WHERE clauses. For defaults, identity, computed columns, or extended properties, use describe_columns instead.")]
    public static async Task<string> DescribeTable(
        DatabaseConnectionFactory dbFactory,
        [Description("Table name, optionally schema-qualified (e.g., 'Orders' or 'dbo.Orders' or 'sales.OrderDetails').")]
        string table)
    {
        if (!TryParseTableName(table, out var schemaName, out var tableName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var columns = await connection.SafeQueryAsync<ColumnSummary>(
            DescribeTableColumnsSql, new { SchemaName = schemaName, TableName = tableName });

        if (!columns.Any())
            return JsonSerializer.Serialize(new { error = $"Table or view '{table}' not found." }, JsonOptions);

        var result = new TableSummary
        {
            Columns = columns.ToList()
        };

        var constraintRows = await connection.SafeQueryAsync<ConstraintRow>(
            DescribeTableConstraintsSql, new { SchemaName = schemaName, TableName = tableName });

        foreach (var group in constraintRows.GroupBy(r => r.IndexName))
        {
            var first = group.First();
            var columnNames = group.OrderBy(r => r.KeyOrdinal).Select(r => r.ColumnName).ToList();

            if (first.IsPrimaryKey)
                result.PrimaryKey = columnNames;

            if (first.IndexType == 1)
                result.ClusteredIndex = new KeyInfo { Name = first.IndexName, Columns = columnNames };

            if (first.IsUniqueConstraint)
                result.UniqueConstraints.Add(new KeyInfo { Name = first.IndexName, Columns = columnNames });
        }

        return JsonSerializer.Serialize(result, JsonOptions);
    }

    [McpServerTool(Name = "describe_columns", ReadOnly = true),
     Description("Get full column details for a table: data types, nullability, primary keys, default values, identity, computed columns, and extended property descriptions. Use this when you need more detail than describe_table provides, such as default constraints or column-level documentation.")]
    public static async Task<string> DescribeColumns(
        DatabaseConnectionFactory dbFactory,
        [Description("Table name, optionally schema-qualified (e.g., 'Orders' or 'dbo.Orders' or 'sales.OrderDetails').")]
        string table)
    {
        if (!TryParseTableName(table, out var schemaName, out var tableName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<ColumnInfo>(
            DescribeColumnsSql, new { SchemaName = schemaName, TableName = tableName });

        if (!results.Any())
            return JsonSerializer.Serialize(new { error = $"Table or view '{table}' not found." }, JsonOptions);

        return JsonSerializer.Serialize(results, JsonOptions);
    }

    private class ConstraintRow
    {
        public string IndexName { get; set; } = "";
        public int IndexType { get; set; }
        public bool IsPrimaryKey { get; set; }
        public bool IsUniqueConstraint { get; set; }
        public string ColumnName { get; set; } = "";
        public int KeyOrdinal { get; set; }
    }

    internal static (string schema, string table) ParseTableName(string input)
    {
        if (!TryParseTableName(input, out var schema, out var table, out var error))
            throw new ArgumentException(error, nameof(input));

        return (schema, table);
    }

    internal static bool TryParseTableName(string? input, out string schema, out string table, out string? error)
    {
        schema = "";
        table = "";
        error = null;

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Object name is required.";
            return false;
        }

        string trimmedInput = input.Trim();
        var parts = new List<string>();
        int position = 0;

        while (position < trimmedInput.Length)
        {
            while (position < trimmedInput.Length && char.IsWhiteSpace(trimmedInput[position]))
            {
                position++;
            }

            if (position >= trimmedInput.Length)
            {
                break;
            }

            string part;

            if (trimmedInput[position] == '[')
            {
                position++;
                var builder = new System.Text.StringBuilder();
                bool closedBracket = false;

                while (position < trimmedInput.Length)
                {
                    char current = trimmedInput[position];
                    if (current == ']')
                    {
                        closedBracket = true;
                        position++;
                        break;
                    }

                    builder.Append(current);
                    position++;
                }

                if (!closedBracket)
                {
                    error = $"Invalid object name format: '{input}'.";
                    return false;
                }

                part = builder.ToString();

                while (position < trimmedInput.Length && char.IsWhiteSpace(trimmedInput[position]))
                {
                    position++;
                }

                if (position < trimmedInput.Length && trimmedInput[position] != '.')
                {
                    error = $"Invalid object name format: '{input}'.";
                    return false;
                }
            }
            else
            {
                int start = position;
                while (position < trimmedInput.Length && trimmedInput[position] != '.')
                {
                    char current = trimmedInput[position];
                    if (current is '[' or ']')
                    {
                        error = $"Invalid object name format: '{input}'.";
                        return false;
                    }

                    position++;
                }

                part = trimmedInput[start..position].Trim();
            }

            if (string.IsNullOrWhiteSpace(part))
            {
                error = $"Invalid object name format: '{input}'.";
                return false;
            }

            parts.Add(part);

            if (position >= trimmedInput.Length)
            {
                break;
            }

            if (trimmedInput[position] != '.')
            {
                error = $"Invalid object name format: '{input}'.";
                return false;
            }

            position++;
            while (position < trimmedInput.Length && char.IsWhiteSpace(trimmedInput[position]))
            {
                position++;
            }

            if (position >= trimmedInput.Length)
            {
                error = $"Invalid object name format: '{input}'.";
                return false;
            }
        }

        if (parts.Any(p => string.IsNullOrWhiteSpace(p)))
        {
            error = $"Invalid object name format: '{input}'.";
            return false;
        }

        if (parts.Count == 1)
        {
            schema = "dbo";
            table = parts[0];
            return true;
        }

        if (parts.Count == 2)
        {
            schema = parts[0];
            table = parts[1];
            return true;
        }

        if (parts.Count == 3)
        {
            // Accept [database].[schema].[object] and use the current connection database.
            schema = parts[1];
            table = parts[2];
            return true;
        }

        error = $"Invalid object name format: '{input}'.";
        return false;
    }
}
