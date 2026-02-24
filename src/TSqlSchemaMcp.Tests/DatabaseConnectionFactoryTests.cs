using System.Data;
using Microsoft.Data.SqlClient;
using TSqlSchemaMcp.Services;
using Xunit;

namespace TSqlSchemaMcp.Tests;

public class DatabaseConnectionFactoryTests
{
    [Fact]
    public void Constructor_WithValidConnectionString_DoesNotThrow()
    {
        var factory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        Assert.NotNull(factory);
    }

    [Fact]
    public void Constructor_WithNull_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new DatabaseConnectionFactory(null!));
    }

    [Fact]
    public void Constructor_WithEmptyString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new DatabaseConnectionFactory(""));
    }

    [Fact]
    public void Constructor_WithWhitespaceOnly_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new DatabaseConnectionFactory("   "));
    }

    [Fact]
    public void CreateConnection_ReturnsIDbConnection()
    {
        var factory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        using var connection = factory.CreateConnection();

        Assert.IsAssignableFrom<IDbConnection>(connection);
        Assert.IsType<SqlConnection>(connection);
    }

    [Fact]
    public void CreateConnection_ReturnsNewInstanceEachCall()
    {
        var factory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        using var conn1 = factory.CreateConnection();
        using var conn2 = factory.CreateConnection();

        Assert.NotSame(conn1, conn2);
    }
}
