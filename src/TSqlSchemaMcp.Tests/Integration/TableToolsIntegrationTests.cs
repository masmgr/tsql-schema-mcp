using System.Text.Json;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class TableToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public TableToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task ListTables_WithSchemaFilter_ReturnsTestSchemaTablesAndViews()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.ListTables(dbFactory, schema: "test_schema");

        var results = JsonSerializer.Deserialize<List<TableInfo>>(json)!;
        Assert.Equal(3, results.Count);
        Assert.Contains(results, t => t.TableName == "__mcp_test_Products" && t.TableType == "BASE TABLE");
        Assert.Contains(results, t => t.TableName == "__mcp_test_OrderItems" && t.TableType == "BASE TABLE");
        Assert.Contains(results, t => t.TableName == "__mcp_test_ActiveProducts" && t.TableType == "VIEW");
        Assert.All(results, t => Assert.Equal("test_schema", t.SchemaName));
    }

    [IntegrationFact]
    public async Task ListTables_WithKeywordFilter_ReturnsMatchingTables()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.ListTables(dbFactory, keyword: "__mcp_test_Products");

        var results = JsonSerializer.Deserialize<List<TableInfo>>(json)!;
        Assert.Contains(results, t => t.TableName == "__mcp_test_Products");
    }

    [IntegrationFact]
    public async Task ListTables_ViewHasCorrectType()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.ListTables(dbFactory, schema: "test_schema", keyword: "ActiveProducts");

        var results = JsonSerializer.Deserialize<List<TableInfo>>(json)!;
        TableInfo view = Assert.Single(results);
        Assert.Equal("VIEW", view.TableType);
        Assert.Equal("__mcp_test_ActiveProducts", view.TableName);
    }

    [IntegrationFact]
    public async Task ListTables_DescriptionFromExtendedProperty()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.ListTables(dbFactory, schema: "test_schema", keyword: "__mcp_test_Products");

        var results = JsonSerializer.Deserialize<List<TableInfo>>(json)!;
        TableInfo products = results.First(t => t.TableName == "__mcp_test_Products");
        Assert.Equal("Integration test product master table", products.Description);
    }

    // --- describe_table (サマリー形式) ---

    [IntegrationFact]
    public async Task DescribeTable_ReturnsColumnsSummary()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_Products");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;
        Assert.Equal(7, result.Columns.Count);

        string[] expectedColumns = ["ProductId", "ProductName", "Price", "TaxRate", "PriceWithTax", "IsActive", "CreatedAt"];
        foreach (string name in expectedColumns)
        {
            Assert.Contains(result.Columns, c => c.Name == name);
        }
    }

    [IntegrationFact]
    public async Task DescribeTable_ColumnTypes()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_Products");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;

        ColumnSummary productName = result.Columns.First(c => c.Name == "ProductName");
        Assert.Equal("nvarchar(200)", productName.Type);

        ColumnSummary price = result.Columns.First(c => c.Name == "Price");
        Assert.Equal("decimal(10,2)", price.Type);

        ColumnSummary createdAt = result.Columns.First(c => c.Name == "CreatedAt");
        Assert.Equal("datetime2(7)", createdAt.Type);
    }

    [IntegrationFact]
    public async Task DescribeTable_ColumnNullability()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_Products");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;

        ColumnSummary productId = result.Columns.First(c => c.Name == "ProductId");
        Assert.False(productId.IsNullable);

        ColumnSummary productName = result.Columns.First(c => c.Name == "ProductName");
        Assert.False(productName.IsNullable);
    }

    [IntegrationFact]
    public async Task DescribeTable_ReturnsPrimaryKey()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_Products");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;
        Assert.NotNull(result.PrimaryKey);
        Assert.Single(result.PrimaryKey);
        Assert.Equal("ProductId", result.PrimaryKey[0]);
    }

    [IntegrationFact]
    public async Task DescribeTable_ReturnsClusteredIndex()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_Products");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;
        Assert.NotNull(result.ClusteredIndex);
        Assert.Equal("PK___mcp_test_Products", result.ClusteredIndex.Name);
        Assert.Single(result.ClusteredIndex.Columns);
        Assert.Equal("ProductId", result.ClusteredIndex.Columns[0]);
    }

    [IntegrationFact]
    public async Task DescribeTable_ReturnsUniqueConstraints()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_Products");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;
        Assert.Single(result.UniqueConstraints);
        Assert.Equal("UQ___mcp_test_Products_ProductName", result.UniqueConstraints[0].Name);
        Assert.Single(result.UniqueConstraints[0].Columns);
        Assert.Equal("ProductName", result.UniqueConstraints[0].Columns[0]);
    }

    [IntegrationFact]
    public async Task DescribeTable_View_NullConstraints()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.__mcp_test_ActiveProducts");

        var result = JsonSerializer.Deserialize<TableSummary>(json)!;
        Assert.NotEmpty(result.Columns);
        Assert.Null(result.PrimaryKey);
        Assert.Null(result.ClusteredIndex);
        Assert.Empty(result.UniqueConstraints);
    }

    [IntegrationFact]
    public async Task DescribeTable_NonexistentTable_ReturnsError()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeTable(dbFactory, "test_schema.NonexistentTable");

        Assert.Contains("error", json);
    }

    // --- describe_columns (詳細カラム情報) ---

    [IntegrationFact]
    public async Task DescribeColumns_ReturnsAllColumns()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.__mcp_test_Products");

        var columns = JsonSerializer.Deserialize<List<ColumnInfo>>(json)!;
        Assert.Equal(7, columns.Count);

        string[] expectedColumns = ["ProductId", "ProductName", "Price", "TaxRate", "PriceWithTax", "IsActive", "CreatedAt"];
        foreach (string name in expectedColumns)
        {
            Assert.Contains(columns, c => c.ColumnName == name);
        }
    }

    [IntegrationFact]
    public async Task DescribeColumns_PrimaryKeyIdentityColumn()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.__mcp_test_Products");

        var columns = JsonSerializer.Deserialize<List<ColumnInfo>>(json)!;
        ColumnInfo productId = columns.First(c => c.ColumnName == "ProductId");
        Assert.True(productId.IsPrimaryKey);
        Assert.True(productId.IsIdentity);
        Assert.False(productId.IsNullable);
    }

    [IntegrationFact]
    public async Task DescribeColumns_ComputedColumn()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.__mcp_test_Products");

        var columns = JsonSerializer.Deserialize<List<ColumnInfo>>(json)!;
        ColumnInfo priceWithTax = columns.First(c => c.ColumnName == "PriceWithTax");
        Assert.True(priceWithTax.IsComputed);
        Assert.NotNull(priceWithTax.ComputedDefinition);
        Assert.Contains("Price", priceWithTax.ComputedDefinition);
        Assert.Contains("TaxRate", priceWithTax.ComputedDefinition);
    }

    [IntegrationFact]
    public async Task DescribeColumns_DefaultValue()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.__mcp_test_Products");

        var columns = JsonSerializer.Deserialize<List<ColumnInfo>>(json)!;
        ColumnInfo price = columns.First(c => c.ColumnName == "Price");
        Assert.NotNull(price.DefaultValue);
        Assert.Contains("0.00", price.DefaultValue);
    }

    [IntegrationFact]
    public async Task DescribeColumns_ExtendedPropertyDescription()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.__mcp_test_Products");

        var columns = JsonSerializer.Deserialize<List<ColumnInfo>>(json)!;
        ColumnInfo productId = columns.First(c => c.ColumnName == "ProductId");
        Assert.Equal("Auto-incrementing product identifier", productId.Description);
    }

    [IntegrationFact]
    public async Task DescribeColumns_DataTypeFormatting()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.__mcp_test_Products");

        var columns = JsonSerializer.Deserialize<List<ColumnInfo>>(json)!;

        ColumnInfo productName = columns.First(c => c.ColumnName == "ProductName");
        Assert.Equal("nvarchar(200)", productName.DataType);

        ColumnInfo price = columns.First(c => c.ColumnName == "Price");
        Assert.Equal("decimal(10,2)", price.DataType);

        ColumnInfo createdAt = columns.First(c => c.ColumnName == "CreatedAt");
        Assert.Equal("datetime2(7)", createdAt.DataType);
    }

    [IntegrationFact]
    public async Task DescribeColumns_NonexistentTable_ReturnsError()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await TableTools.DescribeColumns(dbFactory, "test_schema.NonexistentTable");

        Assert.Contains("error", json);
    }
}
