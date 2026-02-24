using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

[CollectionDefinition("IntegrationTests")]
public class IntegrationTestCollection : ICollectionFixture<IntegrationTestDatabaseFixture>
{
}
