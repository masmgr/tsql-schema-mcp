using System.Text.Json;
using TSqlSchemaMcp.Models;
using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[Collection("IntegrationTests")]
public class RelationshipToolsIntegrationTests
{
    private readonly IntegrationTestDatabaseFixture _fixture;

    public RelationshipToolsIntegrationTests(IntegrationTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [IntegrationFact]
    public async Task ListRelationships_ParentTable_IncomingRelationship()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await RelationshipTools.ListRelationships(dbFactory, "test_schema.__mcp_test_Products");

        var results = JsonSerializer.Deserialize<List<RelationshipInfo>>(json)!;
        RelationshipInfo incoming = Assert.Single(results, r => r.Direction == "Incoming");
        Assert.Equal("__mcp_test_OrderItems", incoming.FromTable);
        Assert.Equal("ProductId", incoming.FromColumn);
        Assert.Equal("__mcp_test_Products", incoming.ToTable);
        Assert.Equal("ProductId", incoming.ToColumn);
    }

    [IntegrationFact]
    public async Task ListRelationships_ChildTable_OutgoingRelationship()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await RelationshipTools.ListRelationships(dbFactory, "test_schema.__mcp_test_OrderItems");

        var results = JsonSerializer.Deserialize<List<RelationshipInfo>>(json)!;
        RelationshipInfo outgoing = Assert.Single(results, r => r.Direction == "Outgoing");
        Assert.Equal("__mcp_test_OrderItems", outgoing.FromTable);
        Assert.Equal("__mcp_test_Products", outgoing.ToTable);
    }

    [IntegrationFact]
    public async Task ListRelationships_DeleteCascadeRule()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await RelationshipTools.ListRelationships(dbFactory, "test_schema.__mcp_test_OrderItems");

        var results = JsonSerializer.Deserialize<List<RelationshipInfo>>(json)!;
        RelationshipInfo fk = results.First();
        Assert.Equal("CASCADE", fk.DeleteRule);
    }

    [IntegrationFact]
    public async Task ListRelationships_UpdateNoActionRule()
    {
        DatabaseConnectionFactory dbFactory = _fixture.DbFactory!;

        string json = await RelationshipTools.ListRelationships(dbFactory, "test_schema.__mcp_test_OrderItems");

        var results = JsonSerializer.Deserialize<List<RelationshipInfo>>(json)!;
        RelationshipInfo fk = results.First();
        Assert.Equal("NO_ACTION", fk.UpdateRule);
    }
}
