using System.Text.Json;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class ColumnSearchToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public ColumnSearchToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task SearchColumns_FindsColumnsAcrossTables()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await ColumnSearchTools.SearchColumns(dbFactory, "ProductId");

        var results = JsonSerializer.Deserialize<List<ColumnSearchResult>>(json)!;
        Assert.Contains(results, r =>
            r.SchemaName == "test_schema" &&
            r.TableName == "__mcp_test_Products" &&
            r.ColumnName == "ProductId");
        Assert.Contains(results, r =>
            r.SchemaName == "test_schema" &&
            r.TableName == "__mcp_test_OrderItems" &&
            r.ColumnName == "ProductId");
    }

    [IntegrationFact]
    public async Task SearchColumns_NoMatch_ReturnsEmptyArray()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await ColumnSearchTools.SearchColumns(dbFactory, "__xyzzy_nonexistent_column__");

        var results = JsonSerializer.Deserialize<List<ColumnSearchResult>>(json)!;
        Assert.Empty(results);
    }
}
