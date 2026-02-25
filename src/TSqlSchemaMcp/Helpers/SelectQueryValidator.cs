namespace TSqlSchemaMcp.Helpers;

internal static class SelectQueryValidator
{
    private static readonly string[] DangerousKeywords =
    [
        "INSERT", "UPDATE", "DELETE", "DROP", "CREATE", "ALTER",
        "TRUNCATE", "EXEC", "EXECUTE", "GRANT", "REVOKE", "DENY",
        "MERGE", "BULK", "OPENROWSET", "OPENQUERY", "OPENDATASOURCE",
        "XP_", "SP_CONFIGURE", "RECONFIGURE", "SHUTDOWN",
        "DBCC", "BACKUP", "RESTORE", "INTO"
    ];

    internal static (bool IsValid, string? Error) Validate(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return (false, "Query is required.");

        string stripped = StripComments(query.Trim());

        if (ContainsSemicolonOutsideStringLiteral(stripped))
            return (false, "Query must not contain semicolons. Only a single SELECT statement is allowed.");

        string upper = stripped.TrimStart();
        if (!upper.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
            && !upper.StartsWith("WITH", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Only SELECT statements are allowed. Query must start with SELECT or WITH (for CTEs).");
        }

        string? found = FindDangerousKeyword(stripped, DangerousKeywords);
        if (found is not null)
            return (false, $"Query contains a disallowed keyword: {found}. Only SELECT statements are allowed.");

        return (true, null);
    }

    internal static string StripComments(string sql)
    {
        var result = new System.Text.StringBuilder(sql.Length);
        int i = 0;

        while (i < sql.Length)
        {
            // 文字列リテラル内はそのまま保持
            if (sql[i] == '\'')
            {
                result.Append(sql[i]);
                i++;
                while (i < sql.Length)
                {
                    result.Append(sql[i]);
                    if (sql[i] == '\'' && i + 1 < sql.Length && sql[i + 1] == '\'')
                    {
                        // エスケープされたシングルクォート
                        result.Append(sql[i + 1]);
                        i += 2;
                    }
                    else if (sql[i] == '\'')
                    {
                        i++;
                        break;
                    }
                    else
                    {
                        i++;
                    }
                }
                continue;
            }

            // 行コメント
            if (i + 1 < sql.Length && sql[i] == '-' && sql[i + 1] == '-')
            {
                // 改行まで読み飛ばし（改行文字自体は残す）
                i += 2;
                while (i < sql.Length && sql[i] != '\n')
                {
                    i++;
                }
                // スペースに置換してトークン境界を保持
                result.Append(' ');
                continue;
            }

            // ブロックコメント（ネスト対応）
            if (i + 1 < sql.Length && sql[i] == '/' && sql[i + 1] == '*')
            {
                int depth = 1;
                i += 2;
                while (i < sql.Length && depth > 0)
                {
                    if (i + 1 < sql.Length && sql[i] == '/' && sql[i + 1] == '*')
                    {
                        depth++;
                        i += 2;
                    }
                    else if (i + 1 < sql.Length && sql[i] == '*' && sql[i + 1] == '/')
                    {
                        depth--;
                        i += 2;
                    }
                    else
                    {
                        i++;
                    }
                }
                // スペースに置換してトークン境界を保持
                result.Append(' ');
                continue;
            }

            result.Append(sql[i]);
            i++;
        }

        return result.ToString();
    }

    internal static bool ContainsSemicolonOutsideStringLiteral(string sql)
    {
        int i = 0;
        bool inString = false;

        while (i < sql.Length)
        {
            if (sql[i] == '\'')
            {
                if (inString)
                {
                    if (i + 1 < sql.Length && sql[i + 1] == '\'')
                    {
                        i += 2;
                        continue;
                    }

                    inString = false;
                    i++;
                    continue;
                }

                inString = true;
                i++;
                continue;
            }

            if (!inString && sql[i] == ';')
            {
                return true;
            }

            i++;
        }

        return false;
    }

    internal static string? FindDangerousKeyword(string sql, string[] keywords)
    {
        int i = 0;
        bool inString = false;

        while (i < sql.Length)
        {
            if (sql[i] == '\'')
            {
                if (inString)
                {
                    // エスケープされたシングルクォートかチェック
                    if (i + 1 < sql.Length && sql[i + 1] == '\'')
                    {
                        i += 2;
                        continue;
                    }
                    inString = false;
                    i++;
                    continue;
                }
                inString = true;
                i++;
                continue;
            }

            if (inString)
            {
                i++;
                continue;
            }

            // 文字列リテラル外でキーワードをチェック
            foreach (string keyword in keywords)
            {
                if (i + keyword.Length > sql.Length)
                    continue;

                // 前方の文字がワード境界か確認
                if (i > 0 && IsWordChar(sql[i - 1]))
                    continue;

                // キーワードが一致するか確認（大文字小文字無視）
                if (!sql.AsSpan(i, keyword.Length).Equals(keyword.AsSpan(), StringComparison.OrdinalIgnoreCase))
                    continue;

                // XP_ は接頭辞として扱う（後方のワード境界チェック不要）
                if (keyword == "XP_" || keyword == "SP_CONFIGURE")
                {
                    return keyword;
                }

                // 後方の文字がワード境界か確認
                int afterKeyword = i + keyword.Length;
                if (afterKeyword < sql.Length && IsWordChar(sql[afterKeyword]))
                    continue;

                return keyword;
            }

            i++;
        }

        return null;
    }

    private static bool IsWordChar(char c)
    {
        return char.IsLetterOrDigit(c) || c == '_';
    }
}
