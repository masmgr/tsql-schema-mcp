using System.Text.Json;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class FunctionToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public FunctionToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task ListFunctions_ReturnsScalarAndTableValuedFunctions()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.ListFunctions(dbFactory, schema: "test_schema");

        var results = JsonSerializer.Deserialize<List<FunctionInfo>>(json)!;
        Assert.Equal(2, results.Count);
        Assert.Contains(results, f => f.FunctionName == "__mcp_test_CalculateTotal");
        Assert.Contains(results, f => f.FunctionName == "__mcp_test_GetOrdersByProduct");
    }

    [IntegrationFact]
    public async Task ListFunctions_FunctionTypesAreCorrect()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.ListFunctions(dbFactory, schema: "test_schema");

        var results = JsonSerializer.Deserialize<List<FunctionInfo>>(json)!;

        FunctionInfo scalar = results.First(f => f.FunctionName == "__mcp_test_CalculateTotal");
        Assert.Equal("SCALAR", scalar.FunctionType);
        Assert.Equal("decimal(18,2)", scalar.ReturnType);

        FunctionInfo tvf = results.First(f => f.FunctionName == "__mcp_test_GetOrdersByProduct");
        Assert.Equal("INLINE_TABLE_VALUED", tvf.FunctionType);
        Assert.Equal("TABLE", tvf.ReturnType);
    }

    [IntegrationFact]
    public async Task DescribeFunction_ScalarFunction_MetadataAndParameters()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.DescribeFunction(dbFactory, "test_schema.__mcp_test_CalculateTotal");

        var result = JsonSerializer.Deserialize<FunctionDetailResult>(json)!;
        Assert.Equal("test_schema", result.SchemaName);
        Assert.Equal("__mcp_test_CalculateTotal", result.FunctionName);
        Assert.Equal("SCALAR", result.FunctionType);
        Assert.Equal("decimal(18,2)", result.ReturnType);

        Assert.Equal(2, result.Parameters.Count);
        Assert.Contains(result.Parameters, p => p.ParameterName == "@Quantity" && p.DataType == "int");
        Assert.Contains(result.Parameters, p => p.ParameterName == "@UnitPrice" && p.DataType == "decimal(10,2)");
    }

    [IntegrationFact]
    public async Task DescribeFunction_ScalarFunction_NoColumns()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.DescribeFunction(dbFactory, "test_schema.__mcp_test_CalculateTotal");

        var result = JsonSerializer.Deserialize<FunctionDetailResult>(json)!;
        Assert.Null(result.Columns);
    }

    [IntegrationFact]
    public async Task DescribeFunction_TableValuedFunction_ReturnsColumns()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.DescribeFunction(dbFactory, "test_schema.__mcp_test_GetOrdersByProduct");

        var result = JsonSerializer.Deserialize<FunctionDetailResult>(json)!;
        Assert.Equal("INLINE_TABLE_VALUED", result.FunctionType);
        Assert.NotNull(result.Columns);
        Assert.Equal(4, result.Columns!.Count);
        Assert.Contains(result.Columns, c => c.ColumnName == "OrderItemId");
        Assert.Contains(result.Columns, c => c.ColumnName == "Quantity");
        Assert.Contains(result.Columns, c => c.ColumnName == "UnitPrice");
        Assert.Contains(result.Columns, c => c.ColumnName == "OrderDate");
    }

    [IntegrationFact]
    public async Task DescribeFunction_TableValuedFunction_ColumnDataTypes()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.DescribeFunction(dbFactory, "test_schema.__mcp_test_GetOrdersByProduct");

        var result = JsonSerializer.Deserialize<FunctionDetailResult>(json)!;
        Assert.NotNull(result.Columns);

        FunctionColumnInfo orderItemId = result.Columns!.First(c => c.ColumnName == "OrderItemId");
        Assert.Equal("int", orderItemId.DataType);

        FunctionColumnInfo unitPrice = result.Columns!.First(c => c.ColumnName == "UnitPrice");
        Assert.Equal("decimal(10,2)", unitPrice.DataType);

        FunctionColumnInfo orderDate = result.Columns!.First(c => c.ColumnName == "OrderDate");
        Assert.Equal("datetime2(7)", orderDate.DataType);
    }

    [IntegrationFact]
    public async Task DescribeFunction_TableValuedFunction_HasParameter()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.DescribeFunction(dbFactory, "test_schema.__mcp_test_GetOrdersByProduct");

        var result = JsonSerializer.Deserialize<FunctionDetailResult>(json)!;
        ParameterInfo param = Assert.Single(result.Parameters);
        Assert.Equal("@ProductId", param.ParameterName);
        Assert.Equal("int", param.DataType);
        Assert.False(param.IsOutput);
    }

    [IntegrationFact]
    public async Task DescribeFunction_NonexistentFunction_ReturnsError()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await FunctionTools.DescribeFunction(dbFactory, "test_schema.NonexistentFunc");

        Assert.Contains("error", json);
    }
}
