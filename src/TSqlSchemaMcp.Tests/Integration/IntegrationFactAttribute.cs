using Microsoft.Data.SqlClient;
using Xunit;

namespace TSqlSchemaMcp.Tests.Integration;

public sealed class IntegrationFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> IsLocalDbAvailable = new(CheckLocalDb);

    public IntegrationFactAttribute()
    {
        if (!IsLocalDbAvailable.Value)
        {
            Skip = "Integration tests require SQL Server LocalDB (MSSQLLocalDB) to be installed.";
        }
    }

    private static bool CheckLocalDb()
    {
        try
        {
            using var connection = new SqlConnection(IntegrationTestDatabaseFixture.MasterConnectionString);
            connection.Open();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
