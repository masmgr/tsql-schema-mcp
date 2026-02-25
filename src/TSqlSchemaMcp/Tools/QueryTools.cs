using System.ComponentModel;
using System.Data;
using System.Text.Json;
using ModelContextProtocol.Server;
using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Services;

namespace TSqlSchemaMcp.Tools;

[McpServerToolType]
public static class QueryTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [McpServerTool(Name = "execute_select_query", ReadOnly = true),
     Description("Execute a SELECT query against the database and return the results. Only SELECT statements are allowed; any data modification statements (INSERT, UPDATE, DELETE, etc.) are rejected. Results are limited to 100 rows by default.")]
    public static async Task<string> ExecuteSelectQuery(
        DatabaseConnectionFactory dbFactory,
        [Description("The SELECT SQL query to execute. Only SELECT statements (including CTEs with WITH) are allowed. Semicolons are not permitted.")]
        string query,
        [Description("Maximum number of rows to return. Defaults to 100.")]
        int? maxRows = 100,
        [Description("Query execution timeout in seconds. Defaults to 30.")]
        int? timeout = 30)
    {
        var (isValid, validationError) = SelectQueryValidator.Validate(query);
        if (!isValid)
            return JsonSerializer.Serialize(new { error = validationError }, JsonOptions);

        int effectiveMaxRows = maxRows is > 0 ? maxRows.Value : 100;
        int effectiveTimeout = timeout is > 0 ? timeout.Value : 30;

        try
        {
            using var connection = dbFactory.CreateConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
            try
            {
                IEnumerable<dynamic> results = await connection.SafeQueryDynamicAsync(
                    query, transaction, effectiveTimeout);

                var rows = results
                    .Select(row => (IDictionary<string, object?>)row)
                    .ToList();

                List<string> columns = rows.Count > 0
                    ? rows[0].Keys.ToList()
                    : new List<string>();

                bool truncated = rows.Count > effectiveMaxRows;
                List<IDictionary<string, object?>> returnedRows = truncated
                    ? rows.Take(effectiveMaxRows).ToList()
                    : rows;

                if (truncated)
                {
                    return JsonSerializer.Serialize(new
                    {
                        Columns = columns,
                        Rows = returnedRows,
                        RowCount = returnedRows.Count,
                        Truncated = true,
                        MaxRows = effectiveMaxRows
                    }, JsonOptions);
                }

                return JsonSerializer.Serialize(new
                {
                    Columns = columns,
                    Rows = returnedRows,
                    RowCount = returnedRows.Count
                }, JsonOptions);
            }
            finally
            {
                transaction.Rollback();
            }
        }
        catch (InvalidOperationException ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, JsonOptions);
        }
    }
}
