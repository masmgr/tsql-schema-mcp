using System.Data;
using System.Data.Common;
using TSqlSchemaMcp.Services;
using Xunit;

namespace TSqlSchemaMcp.Tests.Services;

public class DbConnectionExtensionsTests
{
    [Fact]
    public async Task SafeQueryAsync_Should_rethrow_DbException_without_inner_exception()
    {
        var connection = new ThrowingDbConnection(
            new FakeDbException("Login failed for user 'sa'."));

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => connection.SafeQueryAsync<int>("SELECT 1"));

        Assert.Contains("Login failed for user 'sa'.", ex.Message);
        Assert.Null(ex.InnerException);
    }

    [Fact]
    public async Task SafeQueryFirstOrDefaultAsync_Should_rethrow_DbException_without_inner_exception()
    {
        var connection = new ThrowingDbConnection(
            new FakeDbException("A network-related or instance-specific error occurred."));

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => connection.SafeQueryFirstOrDefaultAsync<int>("SELECT 1"));

        Assert.Contains("A network-related or instance-specific error occurred.", ex.Message);
        Assert.Null(ex.InnerException);
    }

    [Fact]
    public async Task SafeQueryAsync_Should_wrap_with_database_error_prefix()
    {
        var connection = new ThrowingDbConnection(
            new FakeDbException("Some SQL error"));

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => connection.SafeQueryAsync<int>("SELECT 1"));

        Assert.StartsWith("A database error occurred:", ex.Message);
        Assert.Null(ex.InnerException);
    }

    [Fact]
    public async Task SafeExecuteAsync_Should_rethrow_DbException_without_inner_exception()
    {
        var connection = new ThrowingDbConnection(
            new FakeDbException("Permission denied."));

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => connection.SafeExecuteAsync("SET ROWCOUNT 1"));

        Assert.Contains("Permission denied.", ex.Message);
        Assert.Null(ex.InnerException);
    }

#pragma warning disable RCS1194
    private sealed class FakeDbException(string message) : DbException(message);
#pragma warning restore RCS1194

#nullable disable
    private sealed class ThrowingDbConnection(DbException exception) : IDbConnection
    {
        public string ConnectionString
        {
            get => "";
            set { }
        }
#nullable restore

        public int ConnectionTimeout => 30;
        public string Database => "TestDb";
        public ConnectionState State => ConnectionState.Closed;

        public IDbTransaction BeginTransaction() => throw new NotImplementedException();
        public IDbTransaction BeginTransaction(IsolationLevel il) => throw new NotImplementedException();
        public void ChangeDatabase(string databaseName) => throw new NotImplementedException();
        public IDbCommand CreateCommand() => throw exception;

        public void Open() { }

        public void Close() { }
        public void Dispose() { }
    }
}
