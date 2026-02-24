using System.Text.Json;

namespace TSqlSchemaMcp.Helpers;

internal static class ResultLimiter
{
    internal static string Serialize<T>(
        IEnumerable<T> results, int? top, JsonSerializerOptions options)
    {
        List<T> list = results.ToList();
        if (top is not > 0 || list.Count <= top.Value)
            return JsonSerializer.Serialize(list, options);

        List<T> limited = list.Take(top.Value).ToList();
        return JsonSerializer.Serialize(new
        {
            Results = limited,
            TotalCount = list.Count,
            ReturnedCount = limited.Count,
            Truncated = true
        }, options);
    }
}
