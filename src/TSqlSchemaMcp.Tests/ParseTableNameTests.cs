using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests;

public class ParseTableNameTests
{
    [Theory]
    [InlineData("Orders", "dbo", "Orders")]
    [InlineData("dbo.Orders", "dbo", "Orders")]
    [InlineData("sales.OrderDetails", "sales", "OrderDetails")]
    [InlineData("HumanResources.Employee", "HumanResources", "Employee")]
    [InlineData("[dbo].[Orders]", "dbo", "Orders")]
    [InlineData("[sales].[OrderDetails]", "sales", "OrderDetails")]
    [InlineData("[Orders]", "dbo", "Orders")]
    [InlineData("dbo.[Orders]", "dbo", "Orders")]
    [InlineData("[dbo].Orders", "dbo", "Orders")]
    [InlineData("  Orders  ", "dbo", "Orders")]
    public void ParseTableName_ReturnsExpectedSchemaAndTable(
        string input, string expectedSchema, string expectedTable)
    {
        var (schema, table) = TableTools.ParseTableName(input);

        Assert.Equal(expectedSchema, schema);
        Assert.Equal(expectedTable, table);
    }

    [Fact]
    public void ParseTableName_ThreePartName_UsesSchemaAndObjectParts()
    {
        var (schema, table) = TableTools.ParseTableName("MyDb.dbo.Orders");

        Assert.Equal("dbo", schema);
        Assert.Equal("Orders", table);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("dbo.")]
    [InlineData(".Orders")]
    [InlineData("db.schema.table.extra")]
    [InlineData("[dbo].[Order]]History]")]
    public void ParseTableName_InvalidInput_ThrowsArgumentException(string? input)
    {
        Assert.Throws<ArgumentException>(() => TableTools.ParseTableName(input!));
    }

    [Theory]
    [InlineData("[My.Table]", "dbo", "My.Table")]
    [InlineData("[My Schema].[My Table]", "My Schema", "My Table")]
    [InlineData("[db].[schema].[table]", "schema", "table")]
    [InlineData("db.[schema].table", "schema", "table")]
    public void ParseTableName_BracketedSpecialCharacters_ReturnsExpected(
        string input, string expectedSchema, string expectedTable)
    {
        var (schema, table) = TableTools.ParseTableName(input);

        Assert.Equal(expectedSchema, schema);
        Assert.Equal(expectedTable, table);
    }

    [Theory]
    [InlineData(null, "Object name is required.")]
    [InlineData("", "Object name is required.")]
    [InlineData("   ", "Object name is required.")]
    public void TryParseTableName_EmptyOrNull_ReturnsFalseWithExpectedError(
        string? input, string expectedError)
    {
        bool result = TableTools.TryParseTableName(input, out _, out _, out var error);

        Assert.False(result);
        Assert.Equal(expectedError, error);
    }

    [Theory]
    [InlineData("a.b.c.d")]
    [InlineData("a.b.c.d.e")]
    public void TryParseTableName_TooManyParts_ReturnsFalseWithFormatError(string input)
    {
        bool result = TableTools.TryParseTableName(input, out _, out _, out var error);

        Assert.False(result);
        Assert.Contains("Invalid object name format", error);
    }

    [Theory]
    [InlineData(".")]
    [InlineData("dbo.")]
    [InlineData(".Orders")]
    [InlineData("..")]
    public void TryParseTableName_EmptyPart_ReturnsFalse(string input)
    {
        bool result = TableTools.TryParseTableName(input, out _, out _, out var error);

        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void TryParseTableName_InvalidInput_ReturnsFalseAndError()
    {
        bool success = TableTools.TryParseTableName("dbo.", out var schema, out var table, out var error);

        Assert.False(success);
        Assert.Equal("", schema);
        Assert.Equal("", table);
        Assert.NotNull(error);
    }

    [Theory]
    [InlineData("[dbo].[Orders")]
    [InlineData("[dbo]x.[Orders]")]
    [InlineData("dbo.Orders]")]
    [InlineData("db[].[Orders]")]
    [InlineData("[dbo].[Order]]History]")]
    public void TryParseTableName_InvalidBracketUsage_ReturnsFalse(string input)
    {
        bool result = TableTools.TryParseTableName(input, out _, out _, out var error);

        Assert.False(result);
        Assert.Contains("Invalid object name format", error);
    }
}
