using System.Data;
using Microsoft.Data.SqlClient;

namespace TSqlSchemaMcp.Services;

public class DatabaseConnectionFactory
{
    private readonly string _connectionString;

    public DatabaseConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException(
                "Connection string is required. Set TSQL_SCHEMA_MCP_CONNECTION_STRING " +
                "environment variable or pass --connection-string argument.");
        _connectionString = connectionString;
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}
