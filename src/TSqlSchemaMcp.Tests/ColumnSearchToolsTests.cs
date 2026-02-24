using TSqlSchemaMcp.Services;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests;

public class ColumnSearchToolsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchColumns_NullOrWhitespaceKeyword_ReturnsError(string? keyword)
    {
        var dbFactory = new DatabaseConnectionFactory("Server=localhost;Database=Test");

        string json = await ColumnSearchTools.SearchColumns(dbFactory, keyword!);

        Assert.Contains("Keyword is required.", json);
    }
}
