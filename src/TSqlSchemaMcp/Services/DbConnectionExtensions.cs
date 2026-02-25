using System.Data;
using System.Data.Common;
using Dapper;

namespace TSqlSchemaMcp.Services;

internal static class DbConnectionExtensions
{
    internal static async Task<IEnumerable<T>> SafeQueryAsync<T>(
        this IDbConnection connection, string sql, object? param = null)
    {
        try
        {
            return await connection.QueryAsync<T>(sql, param);
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"A database error occurred: {ex.Message}");
        }
    }

    internal static async Task<T?> SafeQueryFirstOrDefaultAsync<T>(
        this IDbConnection connection, string sql, object? param = null)
    {
        try
        {
            return await connection.QueryFirstOrDefaultAsync<T>(sql, param);
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"A database error occurred: {ex.Message}");
        }
    }

    internal static async Task<IEnumerable<dynamic>> SafeQueryDynamicAsync(
        this IDbConnection connection, string sql,
        IDbTransaction? transaction = null, int commandTimeout = 30)
    {
        try
        {
            return await connection.QueryAsync(
                sql,
                param: null,
                transaction: transaction,
                commandTimeout: commandTimeout);
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"A database error occurred: {ex.Message}");
        }
    }

    internal static async Task<int> SafeExecuteAsync(
        this IDbConnection connection, string sql, object? param = null,
        IDbTransaction? transaction = null, int commandTimeout = 30)
    {
        try
        {
            return await connection.ExecuteAsync(
                sql,
                param: param,
                transaction: transaction,
                commandTimeout: commandTimeout);
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"A database error occurred: {ex.Message}");
        }
    }
}
