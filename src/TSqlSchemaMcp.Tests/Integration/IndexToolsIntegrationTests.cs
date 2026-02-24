using System.Text.Json;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class IndexToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public IndexToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task ListIndexes_PrimaryKeyClusteredIndex()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await IndexTools.ListIndexes(dbFactory, "test_schema.__mcp_test_Products");

        var results = JsonSerializer.Deserialize<List<IndexInfo>>(json)!;
        IndexInfo pk = results.First(i => i.IsPrimaryKey);
        Assert.Equal("CLUSTERED", pk.IndexType);
        Assert.True(pk.IsUnique);
        Assert.Contains("ProductId", pk.KeyColumns);
    }

    [IntegrationFact]
    public async Task ListIndexes_UniqueNonclusteredIndex()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await IndexTools.ListIndexes(dbFactory, "test_schema.__mcp_test_Products");

        var results = JsonSerializer.Deserialize<List<IndexInfo>>(json)!;
        IndexInfo uq = results.First(i => i.IndexName.Contains("ProductName"));
        Assert.Equal("NONCLUSTERED", uq.IndexType);
        Assert.True(uq.IsUnique);
        Assert.False(uq.IsPrimaryKey);
        Assert.Contains("ProductName", uq.KeyColumns);
    }

    [IntegrationFact]
    public async Task ListIndexes_FilteredIndexWithIncludedColumns()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await IndexTools.ListIndexes(dbFactory, "test_schema.__mcp_test_OrderItems");

        var results = JsonSerializer.Deserialize<List<IndexInfo>>(json)!;
        IndexInfo filtered = results.First(i => i.IndexName.Contains("ProductId_Active"));
        Assert.Equal("NONCLUSTERED", filtered.IndexType);
        Assert.False(filtered.IsUnique);
        Assert.NotNull(filtered.FilterDefinition);
        Assert.Contains("2024", filtered.FilterDefinition);
        Assert.Contains("Quantity", filtered.IncludedColumns);
        Assert.Contains("UnitPrice", filtered.IncludedColumns);
    }
}
