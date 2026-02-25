namespace TSqlSchemaMcp.Helpers;

internal static class DefinitionTruncator
{
    private static readonly string[] LineSeparators = ["\r\n", "\n"];

    internal static (string Definition, int TotalLines, bool IsTruncated) Truncate(
        string definition, int maxLines)
    {
        string[] lines = definition.Split(LineSeparators, StringSplitOptions.None);
        if (lines.Length <= maxLines)
            return (definition, lines.Length, false);

        string truncated = string.Join('\n', lines.Take(maxLines));
        return (truncated, lines.Length, true);
    }
}
