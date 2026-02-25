using TSqlSchemaMcp.Helpers;
using Xunit;

namespace TSqlSchemaMcp.Tests.Helpers;

public class DefinitionTruncatorTests
{
    [Fact]
    public void Should_not_truncate_when_lines_within_limit()
    {
        string definition = "line1\nline2\nline3";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 5);

        Assert.Equal(definition, result);
        Assert.Equal(3, totalLines);
        Assert.False(isTruncated);
    }

    [Fact]
    public void Should_not_truncate_when_lines_equal_limit()
    {
        string definition = "line1\nline2\nline3";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 3);

        Assert.Equal(definition, result);
        Assert.Equal(3, totalLines);
        Assert.False(isTruncated);
    }

    [Fact]
    public void Should_truncate_when_lines_exceed_limit()
    {
        string definition = "line1\nline2\nline3\nline4\nline5";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 2);

        Assert.Equal("line1\nline2", result);
        Assert.Equal(5, totalLines);
        Assert.True(isTruncated);
    }

    [Fact]
    public void Should_handle_single_line_definition()
    {
        string definition = "SELECT 1";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 1);

        Assert.Equal("SELECT 1", result);
        Assert.Equal(1, totalLines);
        Assert.False(isTruncated);
    }

    [Fact]
    public void Should_handle_empty_string()
    {
        string definition = "";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 10);

        Assert.Equal("", result);
        Assert.Equal(1, totalLines);
        Assert.False(isTruncated);
    }

    [Fact]
    public void Should_truncate_to_one_line()
    {
        string definition = "CREATE VIEW dbo.MyView\nAS\nSELECT 1";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 1);

        Assert.Equal("CREATE VIEW dbo.MyView", result);
        Assert.Equal(3, totalLines);
        Assert.True(isTruncated);
    }

    [Fact]
    public void Should_preserve_line_content_when_truncating()
    {
        string definition = "-- Header comment\nCREATE PROCEDURE dbo.LongProc\nAS\nBEGIN\n    SELECT 1\nEND";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 3);

        Assert.Equal("-- Header comment\nCREATE PROCEDURE dbo.LongProc\nAS", result);
        Assert.Equal(6, totalLines);
        Assert.True(isTruncated);
    }

    [Fact]
    public void Should_handle_crlf_line_endings()
    {
        string definition = "line1\r\nline2\r\nline3\r\nline4";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 2);

        Assert.Equal("line1\nline2", result);
        Assert.Equal(4, totalLines);
        Assert.True(isTruncated);
    }

    [Fact]
    public void Should_not_truncate_crlf_within_limit()
    {
        string definition = "line1\r\nline2\r\nline3";

        var (result, totalLines, isTruncated) = DefinitionTruncator.Truncate(definition, 3);

        Assert.Equal(definition, result);
        Assert.Equal(3, totalLines);
        Assert.False(isTruncated);
    }
}
