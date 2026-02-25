using TSqlSchemaMcp.Helpers;
using Xunit;

namespace TSqlSchemaMcp.Tests.Helpers;

public class SelectQueryValidatorTests
{
    private static readonly string[] DropKeyword = ["DROP"];
    private static readonly string[] UpdateKeyword = ["UPDATE"];
    private static readonly string[] ExecKeyword = ["EXEC"];
    private static readonly string[] DeleteKeyword = ["DELETE"];
    private static readonly string[] XpKeyword = ["XP_"];

    // --- 正常系: 有効なクエリ ---

    [Theory]
    [InlineData("SELECT 1")]
    [InlineData("SELECT * FROM dbo.Table1")]
    [InlineData("  SELECT  col1, col2 FROM t WHERE x = 1")]
    [InlineData("select * from t")]
    [InlineData("Select Top 10 * From t")]
    [InlineData("WITH cte AS (SELECT 1 AS a) SELECT * FROM cte")]
    [InlineData("with cte as (select 1) select * from cte")]
    [InlineData("SELECT * FROM t WHERE Name LIKE '%updated%'")]
    [InlineData("SELECT * FROM t WHERE col = 'INSERT INTO foo VALUES(1)'")]
    [InlineData("SELECT * FROM t WHERE col = 'DELETE FROM t'")]
    [InlineData("SELECT * FROM t WHERE col = 'DROP TABLE t'")]
    [InlineData("SELECT UpdatedAt FROM t")]
    [InlineData("SELECT * FROM Executions")]
    [InlineData("SELECT DeletedFlag FROM t")]
    [InlineData("SELECT * FROM MergedRecords")]
    [InlineData("SELECT * FROM t WHERE Description LIKE '%into%'")]
    [InlineData("SELECT ';' AS SemicolonLiteral")]
    [InlineData("SELECT 'abc;def' AS SemicolonLiteral")]
    [InlineData("SELECT * FROM t ORDER BY col1")]
    [InlineData("SELECT COUNT(*) FROM t GROUP BY col1 HAVING COUNT(*) > 1")]
    public void Validate_ValidQueries_ReturnsTrue(string query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.True(isValid, $"Expected valid but got error: {error}");
        Assert.Null(error);
    }

    // --- 異常系: null/空 ---

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_NullOrEmpty_ReturnsError(string? query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.False(isValid);
        Assert.Equal("Query is required.", error);
    }

    // --- 異常系: SELECT以外のステートメント ---

    [Theory]
    [InlineData("INSERT INTO t VALUES(1)")]
    [InlineData("UPDATE t SET col = 1")]
    [InlineData("DELETE FROM t")]
    [InlineData("DROP TABLE t")]
    [InlineData("CREATE TABLE t (id int)")]
    [InlineData("ALTER TABLE t ADD col int")]
    [InlineData("TRUNCATE TABLE t")]
    [InlineData("EXEC sp_help")]
    [InlineData("EXECUTE sp_help")]
    [InlineData("GRANT SELECT ON t TO user1")]
    [InlineData("MERGE INTO t USING s ON t.id = s.id WHEN MATCHED THEN UPDATE SET t.col = s.col")]
    [InlineData("DBCC CHECKDB")]
    [InlineData("BACKUP DATABASE db TO DISK = 'path'")]
    [InlineData("RESTORE DATABASE db FROM DISK = 'path'")]
    public void Validate_NonSelectStatements_ReturnsError(string query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.False(isValid);
        Assert.NotNull(error);
    }

    // --- 異常系: セミコロン ---

    [Theory]
    [InlineData("SELECT 1; DROP TABLE t")]
    [InlineData("SELECT 1;")]
    [InlineData("SELECT * FROM t WHERE 1=1; DELETE FROM t")]
    public void Validate_WithSemicolons_ReturnsError(string query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.False(isValid);
        Assert.Contains("semicolon", error!, StringComparison.OrdinalIgnoreCase);
    }

    // --- 異常系: SELECT INTO ---

    [Theory]
    [InlineData("SELECT * INTO #temp FROM t")]
    [InlineData("SELECT col1 INTO NewTable FROM t")]
    public void Validate_SelectInto_ReturnsError(string query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.False(isValid);
        Assert.Contains("INTO", error!);
    }

    // --- 異常系: コメントによる回避試行 ---

    [Theory]
    [InlineData("SELECT 1\nDROP TABLE t")]
    [InlineData("SELECT 1 /* */ DROP TABLE t")]
    [InlineData("SELECT 1\nEXEC sp_help")]
    public void Validate_EvasionAttempts_ReturnsError(string query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.False(isValid);
        Assert.NotNull(error);
    }

    // --- 正常系: コメント内の危険キーワードは無視される ---

    [Theory]
    [InlineData("SELECT 1 -- INSERT INTO t")]
    [InlineData("SELECT /* DROP TABLE t */ 1")]
    [InlineData("SELECT /* DELETE FROM t */ * FROM t")]
    public void Validate_DangerousKeywordsInComments_AreIgnored(string query)
    {
        var (isValid, error) = SelectQueryValidator.Validate(query);

        Assert.True(isValid, $"Expected valid but got error: {error}");
    }

    // --- StripComments テスト ---

    [Fact]
    public void StripComments_RemovesLineComments()
    {
        string sql = "SELECT 1 -- this is a comment\nFROM t";
        string result = SelectQueryValidator.StripComments(sql);

        Assert.DoesNotContain("this is a comment", result);
        Assert.Contains("SELECT 1", result);
        Assert.Contains("FROM t", result);
    }

    [Fact]
    public void StripComments_RemovesBlockComments()
    {
        string sql = "SELECT /* block comment */ 1 FROM t";
        string result = SelectQueryValidator.StripComments(sql);

        Assert.DoesNotContain("block comment", result);
        Assert.Contains("SELECT", result);
        Assert.Contains("1 FROM t", result);
    }

    [Fact]
    public void StripComments_HandlesNestedBlockComments()
    {
        string sql = "SELECT /* outer /* inner */ still comment */ 1";
        string result = SelectQueryValidator.StripComments(sql);

        Assert.DoesNotContain("outer", result);
        Assert.DoesNotContain("inner", result);
        Assert.DoesNotContain("still comment", result);
        Assert.Contains("SELECT", result);
        Assert.Contains("1", result);
    }

    [Fact]
    public void StripComments_PreservesCommentsInsideStringLiterals()
    {
        string sql = "SELECT '-- not a comment' FROM t";
        string result = SelectQueryValidator.StripComments(sql);

        Assert.Contains("-- not a comment", result);
    }

    [Fact]
    public void StripComments_PreservesBlockCommentSyntaxInsideStringLiterals()
    {
        string sql = "SELECT '/* not a comment */' FROM t";
        string result = SelectQueryValidator.StripComments(sql);

        Assert.Contains("/* not a comment */", result);
    }

    [Fact]
    public void StripComments_HandlesEscapedQuotesInStrings()
    {
        string sql = "SELECT 'it''s -- fine' FROM t";
        string result = SelectQueryValidator.StripComments(sql);

        Assert.Contains("it''s -- fine", result);
    }

    // --- ContainsSemicolonOutsideStringLiteral テスト ---

    [Fact]
    public void ContainsSemicolonOutsideStringLiteral_SemicolonInStringLiteral_ReturnsFalse()
    {
        bool contains = SelectQueryValidator.ContainsSemicolonOutsideStringLiteral("SELECT 'abc;def' AS X");

        Assert.False(contains);
    }

    [Fact]
    public void ContainsSemicolonOutsideStringLiteral_StatementTerminator_ReturnsTrue()
    {
        bool contains = SelectQueryValidator.ContainsSemicolonOutsideStringLiteral("SELECT 1;");

        Assert.True(contains);
    }

    // --- FindDangerousKeyword テスト ---

    [Fact]
    public void FindDangerousKeyword_FindsKeywordAtStart()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "DROP TABLE t", DropKeyword);

        Assert.Equal("DROP", found);
    }

    [Fact]
    public void FindDangerousKeyword_FindsKeywordInMiddle()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT 1 DROP TABLE t", DropKeyword);

        Assert.Equal("DROP", found);
    }

    [Fact]
    public void FindDangerousKeyword_IgnoresKeywordInsideStringLiteral()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT 'DROP TABLE t'", DropKeyword);

        Assert.Null(found);
    }

    [Fact]
    public void FindDangerousKeyword_IgnoresKeywordAsPartOfIdentifier()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT UpdatedAt FROM t", UpdateKeyword);

        Assert.Null(found);
    }

    [Fact]
    public void FindDangerousKeyword_IgnoresKeywordAsPartOfTableName()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT * FROM Executions", ExecKeyword);

        Assert.Null(found);
    }

    [Fact]
    public void FindDangerousKeyword_DetectsKeywordCaseInsensitively()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT 1 drop TABLE t", DropKeyword);

        Assert.Equal("DROP", found);
    }

    [Fact]
    public void FindDangerousKeyword_DetectsXpPrefix()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT 1 xp_cmdshell 'dir'", XpKeyword);

        Assert.Equal("XP_", found);
    }

    [Fact]
    public void FindDangerousKeyword_HandlesEscapedQuotesInStrings()
    {
        string? found = SelectQueryValidator.FindDangerousKeyword(
            "SELECT 'it''s a DELETE' FROM t", DeleteKeyword);

        Assert.Null(found);
    }
}
