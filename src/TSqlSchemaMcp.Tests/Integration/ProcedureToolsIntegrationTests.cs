using System.Text.Json;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class ProcedureToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public ProcedureToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task ListProcedures_WithSchemaFilter()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await ProcedureTools.ListProcedures(dbFactory, schema: "test_schema");

        var results = JsonSerializer.Deserialize<List<ProcedureInfo>>(json)!;
        ProcedureInfo proc = Assert.Single(results);
        Assert.Equal("test_schema", proc.SchemaName);
        Assert.Equal("__mcp_test_GetProductSummary", proc.ProcedureName);
        Assert.NotEqual(default, proc.CreateDate);
        Assert.NotEqual(default, proc.ModifyDate);
    }

    [IntegrationFact]
    public async Task DescribeProcedure_ReturnsAllParameters()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await ProcedureTools.DescribeProcedure(dbFactory, "test_schema.__mcp_test_GetProductSummary");

        var result = JsonSerializer.Deserialize<ProcedureDetailResult>(json)!;
        Assert.Equal(3, result.Parameters.Count);
    }

    [IntegrationFact]
    public async Task DescribeProcedure_InputAndOutputParameters()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await ProcedureTools.DescribeProcedure(dbFactory, "test_schema.__mcp_test_GetProductSummary");

        var result = JsonSerializer.Deserialize<ProcedureDetailResult>(json)!;

        ParameterInfo input = result.Parameters.First(p => p.ParameterName == "@ProductId");
        Assert.Equal("int", input.DataType);
        Assert.False(input.IsOutput);
        Assert.Equal(1, input.OrdinalPosition);

        ParameterInfo totalOrders = result.Parameters.First(p => p.ParameterName == "@TotalOrders");
        Assert.True(totalOrders.IsOutput);
        Assert.Equal(2, totalOrders.OrdinalPosition);

        ParameterInfo totalQuantity = result.Parameters.First(p => p.ParameterName == "@TotalQuantity");
        Assert.True(totalQuantity.IsOutput);
        Assert.Equal(3, totalQuantity.OrdinalPosition);
    }

    [IntegrationFact]
    public async Task DescribeProcedure_NonexistentProcedure_ReturnsError()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await ProcedureTools.DescribeProcedure(dbFactory, "test_schema.NonexistentProc");

        Assert.Contains("error", json);
    }
}
