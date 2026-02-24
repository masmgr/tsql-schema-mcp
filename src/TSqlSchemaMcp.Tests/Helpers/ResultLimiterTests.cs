using System.Text.Json;
using TSqlSchemaMcp.Helpers;
using Xunit;

namespace TSqlSchemaMcp.Tests.Helpers;

public class ResultLimiterTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [Fact]
    public void Should_return_flat_array_when_top_is_null()
    {
        var items = new[] { new TestItem("A"), new TestItem("B"), new TestItem("C") };

        string result = ResultLimiter.Serialize(items, null, JsonOptions);

        var array = JsonSerializer.Deserialize<TestItem[]>(result, JsonOptions);
        Assert.NotNull(array);
        Assert.Equal(3, array.Length);
    }

    [Fact]
    public void Should_return_flat_array_when_top_is_zero()
    {
        var items = new[] { new TestItem("A"), new TestItem("B") };

        string result = ResultLimiter.Serialize(items, 0, JsonOptions);

        var array = JsonSerializer.Deserialize<TestItem[]>(result, JsonOptions);
        Assert.NotNull(array);
        Assert.Equal(2, array.Length);
    }

    [Fact]
    public void Should_return_flat_array_when_count_within_top()
    {
        var items = new[] { new TestItem("A"), new TestItem("B") };

        string result = ResultLimiter.Serialize(items, 5, JsonOptions);

        var array = JsonSerializer.Deserialize<TestItem[]>(result, JsonOptions);
        Assert.NotNull(array);
        Assert.Equal(2, array.Length);
    }

    [Fact]
    public void Should_return_flat_array_when_count_equals_top()
    {
        var items = new[] { new TestItem("A"), new TestItem("B"), new TestItem("C") };

        string result = ResultLimiter.Serialize(items, 3, JsonOptions);

        var array = JsonSerializer.Deserialize<TestItem[]>(result, JsonOptions);
        Assert.NotNull(array);
        Assert.Equal(3, array.Length);
    }

    [Fact]
    public void Should_return_wrapper_when_count_exceeds_top()
    {
        var items = new[] { new TestItem("A"), new TestItem("B"), new TestItem("C"), new TestItem("D"), new TestItem("E") };

        string result = ResultLimiter.Serialize(items, 2, JsonOptions);

        using var doc = JsonDocument.Parse(result);
        JsonElement root = doc.RootElement;

        Assert.True(root.TryGetProperty("Results", out JsonElement results));
        Assert.Equal(2, results.GetArrayLength());
        Assert.Equal(5, root.GetProperty("TotalCount").GetInt32());
        Assert.Equal(2, root.GetProperty("ReturnedCount").GetInt32());
        Assert.True(root.GetProperty("Truncated").GetBoolean());
    }

    [Fact]
    public void Should_return_first_N_items_in_order()
    {
        var items = new[] { new TestItem("First"), new TestItem("Second"), new TestItem("Third") };

        string result = ResultLimiter.Serialize(items, 2, JsonOptions);

        using var doc = JsonDocument.Parse(result);
        JsonElement results = doc.RootElement.GetProperty("Results");
        Assert.Equal("First", results[0].GetProperty("Name").GetString());
        Assert.Equal("Second", results[1].GetProperty("Name").GetString());
    }

    [Fact]
    public void Should_return_flat_array_for_empty_collection()
    {
        var items = Array.Empty<TestItem>();

        string result = ResultLimiter.Serialize(items, 10, JsonOptions);

        var array = JsonSerializer.Deserialize<TestItem[]>(result, JsonOptions);
        Assert.NotNull(array);
        Assert.Empty(array);
    }

    [Fact]
    public void Should_return_flat_array_when_top_is_negative()
    {
        var items = new[] { new TestItem("A"), new TestItem("B") };

        string result = ResultLimiter.Serialize(items, -1, JsonOptions);

        var array = JsonSerializer.Deserialize<TestItem[]>(result, JsonOptions);
        Assert.NotNull(array);
        Assert.Equal(2, array.Length);
    }

    private record TestItem(string Name);
}
