using System.Text.Json;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class QueryToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public QueryToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_SimpleSelect_ReturnsResults()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "SELECT ProductId, ProductName, Price FROM test_schema.__mcp_test_Products ORDER BY ProductId");

        using var doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        Assert.False(root.TryGetProperty("error", out _));
        Assert.True(root.TryGetProperty("Columns", out JsonElement columns));
        Assert.Equal(3, columns.GetArrayLength());
        Assert.Equal("ProductId", columns[0].GetString());
        Assert.Equal("ProductName", columns[1].GetString());
        Assert.Equal("Price", columns[2].GetString());

        Assert.True(root.TryGetProperty("Rows", out JsonElement rows));
        Assert.Equal(3, rows.GetArrayLength());

        Assert.True(root.TryGetProperty("RowCount", out JsonElement rowCount));
        Assert.Equal(3, rowCount.GetInt32());
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_WithCte_ReturnsResults()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string query = """
            WITH ProductCte AS (
                SELECT ProductId, ProductName
                FROM test_schema.__mcp_test_Products
            )
            SELECT * FROM ProductCte
            """;

        string json = await QueryTools.ExecuteSelectQuery(dbFactory, query);

        using var doc = JsonDocument.Parse(json);
        Assert.False(doc.RootElement.TryGetProperty("error", out _));
        Assert.True(doc.RootElement.TryGetProperty("Rows", out JsonElement rows));
        Assert.Equal(3, rows.GetArrayLength());
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_MaxRowsTruncation_ReturnsTruncatedMetadata()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "SELECT * FROM test_schema.__mcp_test_Products",
            maxRows: 1);

        using var doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        Assert.True(root.TryGetProperty("Truncated", out JsonElement truncated));
        Assert.True(truncated.GetBoolean());
        Assert.True(root.TryGetProperty("MaxRows", out JsonElement maxRows));
        Assert.Equal(1, maxRows.GetInt32());
        Assert.True(root.TryGetProperty("RowCount", out JsonElement rowCount));
        Assert.Equal(1, rowCount.GetInt32());
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_NoTruncation_DoesNotIncludeTruncatedField()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "SELECT * FROM test_schema.__mcp_test_Products",
            maxRows: 100);

        using var doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        Assert.False(root.TryGetProperty("Truncated", out _));
        Assert.False(root.TryGetProperty("MaxRows", out _));
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_InvalidSql_ReturnsDatabaseError()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "SELECT * FROM nonexistent_table_xyz");

        Assert.Contains("error", json);
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_InsertStatement_RejectedByValidator()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "INSERT INTO test_schema.__mcp_test_Products (ProductName, Price, TaxRate) VALUES ('Test', 1.00, 0.10)");

        Assert.Contains("error", json);
        Assert.Contains("Only SELECT statements are allowed", json);
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_EmptyResult_ReturnsEmptyRows()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "SELECT * FROM test_schema.__mcp_test_Products WHERE ProductName = 'NonExistent'");

        using var doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        Assert.False(root.TryGetProperty("error", out _));
        Assert.True(root.TryGetProperty("Rows", out JsonElement rows));
        Assert.Equal(0, rows.GetArrayLength());
        Assert.True(root.TryGetProperty("RowCount", out JsonElement rowCount));
        Assert.Equal(0, rowCount.GetInt32());
    }

    [IntegrationFact]
    public async Task ExecuteSelectQuery_WithWhereClause_ReturnsFilteredResults()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await QueryTools.ExecuteSelectQuery(
            dbFactory,
            "SELECT ProductName FROM test_schema.__mcp_test_Products WHERE ProductName = 'Widget'");

        using var doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        Assert.True(root.TryGetProperty("Rows", out JsonElement rows));
        Assert.Equal(1, rows.GetArrayLength());
        Assert.Equal("Widget", rows[0].GetProperty("ProductName").GetString());
    }
}
