using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class FunctionTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    internal const string DescribeFunctionParamsSql = """
        SELECT
            par.name         AS ParameterName,
            par.parameter_id AS OrdinalPosition,
            CASE
                WHEN tp.name IN ('nvarchar','nchar','varchar','char','binary','varbinary')
                    THEN tp.name + '(' + CASE WHEN par.max_length = -1 THEN 'max'
                         WHEN tp.name IN ('nvarchar','nchar') THEN CAST(par.max_length/2 AS VARCHAR)
                         ELSE CAST(par.max_length AS VARCHAR) END + ')'
                WHEN tp.name IN ('decimal','numeric')
                    THEN tp.name + '(' + CAST(par.[precision] AS VARCHAR) + ',' + CAST(par.scale AS VARCHAR) + ')'
                WHEN tp.name IN ('datetime2','datetimeoffset','time')
                    THEN tp.name + '(' + CAST(par.scale AS VARCHAR) + ')'
                ELSE tp.name
            END AS DataType,
            par.is_output    AS IsOutput,
            CAST(NULL AS BIT) AS HasDefault,
            CAST(NULL AS NVARCHAR(4000)) AS DefaultValue,
            CAST(ep.value AS NVARCHAR(4000)) AS [Description]
        FROM sys.parameters par
        INNER JOIN sys.types tp ON par.user_type_id = tp.user_type_id
        INNER JOIN sys.objects o ON par.object_id = o.object_id
        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
        LEFT JOIN sys.extended_properties ep
            ON ep.major_id = par.object_id AND ep.minor_id = par.parameter_id
            AND ep.class = 2 AND ep.name = 'MS_Description'
        WHERE o.name = @FunctionName
          AND s.name = @SchemaName
          AND o.type IN ('FN', 'IF', 'TF')
          AND par.parameter_id > 0
        ORDER BY par.parameter_id
        """;

    [McpServerTool(Name = "list_functions", ReadOnly = true),
     Description("List user-defined functions (scalar, inline table-valued, multi-statement table-valued), optionally filtered by schema name and/or keyword. Returns function type and return type. Use describe_function for parameters, output columns, and dependencies.")]
    public static async Task<string> ListFunctions(
        DatabaseConnectionFactory dbFactory,
        [Description("Optional schema name to filter by (e.g., 'dbo', 'sales'). Matching behavior follows the database collation.")]
        string? schema = null,
        [Description("Optional keyword to search in function names. Partial match using database collation rules.")]
        string? keyword = null,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        const string sql = """
            SELECT
                s.name           AS SchemaName,
                o.name           AS FunctionName,
                CASE o.type
                    WHEN 'FN' THEN 'SCALAR'
                    WHEN 'IF' THEN 'INLINE_TABLE_VALUED'
                    WHEN 'TF' THEN 'MULTI_STATEMENT_TABLE_VALUED'
                END              AS FunctionType,
                CASE
                    WHEN o.type = 'FN' THEN
                        CASE
                            WHEN tp.name IN ('nvarchar','nchar','varchar','char','binary','varbinary')
                                THEN tp.name + '(' + CASE WHEN ret.max_length = -1 THEN 'max'
                                     WHEN tp.name IN ('nvarchar','nchar') THEN CAST(ret.max_length/2 AS VARCHAR)
                                     ELSE CAST(ret.max_length AS VARCHAR) END + ')'
                            WHEN tp.name IN ('decimal','numeric')
                                THEN tp.name + '(' + CAST(ret.[precision] AS VARCHAR) + ',' + CAST(ret.scale AS VARCHAR) + ')'
                            WHEN tp.name IN ('datetime2','datetimeoffset','time')
                                THEN tp.name + '(' + CAST(ret.scale AS VARCHAR) + ')'
                            ELSE tp.name
                        END
                    ELSE 'TABLE'
                END              AS ReturnType,
                o.create_date    AS CreateDate,
                o.modify_date    AS ModifyDate,
                CAST(ep.value AS NVARCHAR(4000)) AS [Description]
            FROM sys.objects o
            INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
            LEFT JOIN sys.parameters ret
                ON ret.object_id = o.object_id AND ret.parameter_id = 0
            LEFT JOIN sys.types tp
                ON ret.user_type_id = tp.user_type_id
            LEFT JOIN sys.extended_properties ep
                ON ep.major_id = o.object_id AND ep.minor_id = 0
                AND ep.class = 1 AND ep.name = 'MS_Description'
            WHERE o.type IN ('FN', 'IF', 'TF')
              AND (@Schema IS NULL OR s.name = @Schema)
              AND (@Keyword IS NULL OR o.name LIKE '%' + @Keyword + '%')
            ORDER BY s.name, o.name
            """;

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<FunctionInfo>(sql, new { Schema = schema, Keyword = keyword });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }

    [McpServerTool(Name = "describe_function", ReadOnly = true),
     Description("Get detailed information about a user-defined function: type (scalar/table-valued), return type, parameters, output columns for table-valued functions, and referenced objects (dependencies). Use get_object_definition to retrieve the full SQL source code.")]
    public static async Task<string> DescribeFunction(
        DatabaseConnectionFactory dbFactory,
        [Description("Function name, optionally schema-qualified (e.g., 'CalculateTotal' or 'dbo.CalculateTotal').")]
        string function)
    {
        if (!TableTools.TryParseTableName(function, out var schemaName, out var functionName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        const string metaSql = """
            SELECT
                s.name           AS SchemaName,
                o.name           AS FunctionName,
                CASE o.type
                    WHEN 'FN' THEN 'SCALAR'
                    WHEN 'IF' THEN 'INLINE_TABLE_VALUED'
                    WHEN 'TF' THEN 'MULTI_STATEMENT_TABLE_VALUED'
                END              AS FunctionType,
                CASE
                    WHEN o.type = 'FN' THEN
                        CASE
                            WHEN tp.name IN ('nvarchar','nchar','varchar','char','binary','varbinary')
                                THEN tp.name + '(' + CASE WHEN ret.max_length = -1 THEN 'max'
                                     WHEN tp.name IN ('nvarchar','nchar') THEN CAST(ret.max_length/2 AS VARCHAR)
                                     ELSE CAST(ret.max_length AS VARCHAR) END + ')'
                            WHEN tp.name IN ('decimal','numeric')
                                THEN tp.name + '(' + CAST(ret.[precision] AS VARCHAR) + ',' + CAST(ret.scale AS VARCHAR) + ')'
                            WHEN tp.name IN ('datetime2','datetimeoffset','time')
                                THEN tp.name + '(' + CAST(ret.scale AS VARCHAR) + ')'
                            ELSE tp.name
                        END
                    ELSE 'TABLE'
                END              AS ReturnType,
                CAST(ep.value AS NVARCHAR(4000)) AS [Description]
            FROM sys.objects o
            INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
            LEFT JOIN sys.parameters ret
                ON ret.object_id = o.object_id AND ret.parameter_id = 0
            LEFT JOIN sys.types tp
                ON ret.user_type_id = tp.user_type_id
            LEFT JOIN sys.extended_properties ep
                ON ep.major_id = o.object_id AND ep.minor_id = 0
                AND ep.class = 1 AND ep.name = 'MS_Description'
            WHERE o.name = @FunctionName
              AND s.name = @SchemaName
              AND o.type IN ('FN', 'IF', 'TF')
            """;

        const string columnsSql = """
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
                c.is_nullable AS IsNullable
            FROM sys.columns c
            INNER JOIN sys.types tp ON c.user_type_id = tp.user_type_id
            INNER JOIN sys.objects o ON c.object_id = o.object_id
            INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
            WHERE o.name = @FunctionName
              AND s.name = @SchemaName
              AND o.type IN ('IF', 'TF')
            ORDER BY c.column_id
            """;

        using var connection = dbFactory.CreateConnection();

        var meta = await connection.SafeQueryFirstOrDefaultAsync<FunctionInfo>(metaSql, new { SchemaName = schemaName, FunctionName = functionName });
        if (meta is null)
            return JsonSerializer.Serialize(new { error = $"User-defined function '{function}' not found." }, JsonOptions);

        var parameters = await connection.SafeQueryAsync<ParameterInfo>(DescribeFunctionParamsSql, new { SchemaName = schemaName, FunctionName = functionName });

        var result = new FunctionDetailResult
        {
            SchemaName = meta.SchemaName,
            FunctionName = meta.FunctionName,
            FunctionType = meta.FunctionType,
            ReturnType = meta.ReturnType,
            Description = meta.Description,
            Parameters = parameters.ToList()
        };

        if (meta.FunctionType is "INLINE_TABLE_VALUED" or "MULTI_STATEMENT_TABLE_VALUED")
        {
            var columns = await connection.SafeQueryAsync<FunctionColumnInfo>(columnsSql, new { SchemaName = schemaName, FunctionName = functionName });
            result.Columns = columns.ToList();
        }

        var dependencies = await connection.SafeQueryAsync<ReferencedObject>(
            DependencySql.ReferencedObjectsSql, new { SchemaName = schemaName, ObjectName = functionName });
        result.Dependencies = dependencies.ToList();

        return JsonSerializer.Serialize(result, JsonOptions);
    }
}
