using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests;

public class QueryToolsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExecuteSelectQuery_NullOrEmptyQuery_ReturnsError(string? query)
    {
        var dbFactory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        string json = await QueryTools.ExecuteSelectQuery(dbFactory, query!);

        Assert.Contains("Query is required.", json);
    }

    [Theory]
    [InlineData("INSERT INTO t VALUES(1)")]
    [InlineData("DELETE FROM t")]
    [InlineData("DROP TABLE t")]
    [InlineData("UPDATE t SET col = 1")]
    public async Task ExecuteSelectQuery_NonSelectQuery_ReturnsError(string query)
    {
        var dbFactory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        string json = await QueryTools.ExecuteSelectQuery(dbFactory, query);

        Assert.Contains("error", json);
        Assert.Contains("Only SELECT statements are allowed", json);
    }

    [Fact]
    public async Task ExecuteSelectQuery_QueryWithSemicolon_ReturnsError()
    {
        var dbFactory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        string json = await QueryTools.ExecuteSelectQuery(dbFactory, "SELECT 1; DROP TABLE t");

        Assert.Contains("error", json);
        Assert.Contains("semicolon", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExecuteSelectQuery_SelectInto_ReturnsError()
    {
        var dbFactory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        string json = await QueryTools.ExecuteSelectQuery(dbFactory, "SELECT * INTO #temp FROM t");

        Assert.Contains("error", json);
        Assert.Contains("INTO", json);
    }
}
