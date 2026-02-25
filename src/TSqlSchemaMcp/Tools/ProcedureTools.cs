using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class ProcedureTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    internal const string DescribeProcedureParamsSql = """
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
        INNER JOIN sys.procedures p ON par.object_id = p.object_id
        INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
        LEFT JOIN sys.extended_properties ep
            ON ep.major_id = par.object_id AND ep.minor_id = par.parameter_id
            AND ep.class = 2 AND ep.name = 'MS_Description'
        WHERE p.name = @ProcedureName
          AND s.name = @SchemaName
        ORDER BY par.parameter_id
        """;

    [McpServerTool(Name = "list_procedures", ReadOnly = true),
     Description("List stored procedures in the database, optionally filtered by schema name and/or keyword. Returns schema, name, create/modify dates, and description. Use describe_procedure to see parameters and dependencies for a specific procedure.")]
    public static async Task<string> ListProcedures(
        DatabaseConnectionFactory dbFactory,
        [Description("Optional schema name to filter by (e.g., 'dbo', 'sales'). Matching behavior follows the database collation.")]
        string? schema = null,
        [Description("Optional keyword to search in procedure names. Partial match using database collation rules.")]
        string? keyword = null,
        [Description("Optional maximum number of results to return.")]
        int? top = null)
    {
        const string sql = """
            SELECT
                s.name           AS SchemaName,
                p.name           AS ProcedureName,
                p.create_date    AS CreateDate,
                p.modify_date    AS ModifyDate,
                CAST(ep.value AS NVARCHAR(4000)) AS [Description]
            FROM sys.procedures p
            INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
            LEFT JOIN sys.extended_properties ep
                ON ep.major_id = p.object_id AND ep.minor_id = 0
                AND ep.class = 1 AND ep.name = 'MS_Description'
            WHERE (@Schema IS NULL OR s.name = @Schema)
              AND (@Keyword IS NULL OR p.name LIKE '%' + @Keyword + '%')
            ORDER BY s.name, p.name
            """;

        using var connection = dbFactory.CreateConnection();
        var results = await connection.SafeQueryAsync<ProcedureInfo>(sql, new { Schema = schema, Keyword = keyword });
        return ResultLimiter.Serialize(results, top, JsonOptions);
    }

    [McpServerTool(Name = "describe_procedure", ReadOnly = true),
     Description("Get parameter details and referenced objects (dependencies) for a stored procedure. Returns parameter names, types, and direction (input/output). Use get_object_definition to retrieve the full SQL source code.")]
    public static async Task<string> DescribeProcedure(
        DatabaseConnectionFactory dbFactory,
        [Description("Procedure name, optionally schema-qualified (e.g., 'GetOrders' or 'dbo.GetOrders').")]
        string procedure)
    {
        if (!TableTools.TryParseTableName(procedure, out var schemaName, out var procedureName, out var error))
            return JsonSerializer.Serialize(new { error }, JsonOptions);

        const string metaSql = """
            SELECT
                s.name           AS SchemaName,
                p.name           AS ProcedureName,
                p.create_date    AS CreateDate,
                p.modify_date    AS ModifyDate,
                CAST(ep.value AS NVARCHAR(4000)) AS [Description]
            FROM sys.procedures p
            INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
            LEFT JOIN sys.extended_properties ep
                ON ep.major_id = p.object_id AND ep.minor_id = 0
                AND ep.class = 1 AND ep.name = 'MS_Description'
            WHERE p.name = @ProcedureName AND s.name = @SchemaName
            """;

        using var connection = dbFactory.CreateConnection();

        var meta = await connection.SafeQueryFirstOrDefaultAsync<ProcedureInfo>(metaSql, new { SchemaName = schemaName, ProcedureName = procedureName });
        if (meta is null)
            return JsonSerializer.Serialize(new { error = $"Stored procedure '{procedure}' not found." }, JsonOptions);

        var parameters = await connection.SafeQueryAsync<ParameterInfo>(DescribeProcedureParamsSql, new { SchemaName = schemaName, ProcedureName = procedureName });
        var dependencies = await connection.SafeQueryAsync<ReferencedObject>(
            DependencySql.ReferencedObjectsSql, new { SchemaName = schemaName, ObjectName = procedureName });

        var result = new ProcedureDetailResult
        {
            SchemaName = meta.SchemaName,
            ProcedureName = meta.ProcedureName,
            Description = meta.Description,
            Parameters = parameters.ToList(),
            Dependencies = dependencies.ToList()
        };
        return JsonSerializer.Serialize(result, JsonOptions);
    }
}
