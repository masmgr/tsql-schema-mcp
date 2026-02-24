using System.Text.Json;
using TSqlSchemaMcp.Models;
using Xunit;

namespace TSqlSchemaMcp.Tests.Models;

public class ModelSerializationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [Fact]
    public void TableInfo_RoundTripsJsonCorrectly()
    {
        var original = new TableInfo
        {
            SchemaName = "dbo",
            TableName = "Customers",
            TableType = "BASE TABLE",
            RowCount = 42,
            Description = "Customer master table"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<TableInfo>(json, JsonOptions)!;

        Assert.Equal(original.SchemaName, deserialized.SchemaName);
        Assert.Equal(original.TableName, deserialized.TableName);
        Assert.Equal(original.TableType, deserialized.TableType);
        Assert.Equal(original.RowCount, deserialized.RowCount);
        Assert.Equal(original.Description, deserialized.Description);
    }

    [Fact]
    public void TableInfo_NullDescription_RoundTripsCorrectly()
    {
        var original = new TableInfo
        {
            SchemaName = "dbo",
            TableName = "Orders",
            TableType = "BASE TABLE",
            RowCount = 100,
            Description = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<TableInfo>(json, JsonOptions)!;

        Assert.Null(deserialized.Description);
    }

    [Fact]
    public void ColumnInfo_RoundTripsJsonCorrectly()
    {
        var original = new ColumnInfo
        {
            ColumnName = "CustomerID",
            OrdinalPosition = 1,
            DataType = "int",
            IsNullable = false,
            IsPrimaryKey = true,
            IsIdentity = true,
            IsComputed = false,
            DefaultValue = null,
            ComputedDefinition = null,
            Description = "Primary key"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ColumnInfo>(json, JsonOptions)!;

        Assert.Equal(original.ColumnName, deserialized.ColumnName);
        Assert.Equal(original.OrdinalPosition, deserialized.OrdinalPosition);
        Assert.Equal(original.DataType, deserialized.DataType);
        Assert.Equal(original.IsNullable, deserialized.IsNullable);
        Assert.Equal(original.IsPrimaryKey, deserialized.IsPrimaryKey);
        Assert.Equal(original.IsIdentity, deserialized.IsIdentity);
        Assert.Equal(original.IsComputed, deserialized.IsComputed);
        Assert.Equal(original.DefaultValue, deserialized.DefaultValue);
        Assert.Equal(original.ComputedDefinition, deserialized.ComputedDefinition);
        Assert.Equal(original.Description, deserialized.Description);
    }

    [Fact]
    public void ColumnInfo_WithComputedColumn_RoundTripsCorrectly()
    {
        var original = new ColumnInfo
        {
            ColumnName = "PriceWithTax",
            OrdinalPosition = 5,
            DataType = "decimal(10,2)",
            IsNullable = false,
            IsPrimaryKey = false,
            IsIdentity = false,
            IsComputed = true,
            DefaultValue = null,
            ComputedDefinition = "([Price]*(1+[TaxRate]))",
            Description = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ColumnInfo>(json, JsonOptions)!;

        Assert.True(deserialized.IsComputed);
        Assert.Equal(original.ComputedDefinition, deserialized.ComputedDefinition);
        Assert.Null(deserialized.DefaultValue);
    }

    [Fact]
    public void RelationshipInfo_RoundTripsJsonCorrectly()
    {
        var original = new RelationshipInfo
        {
            ConstraintName = "FK_Orders_Customers",
            Direction = "Outgoing",
            FromSchema = "sales",
            FromTable = "Orders",
            FromColumn = "CustomerID",
            ToSchema = "dbo",
            ToTable = "Customers",
            ToColumn = "CustomerID",
            DeleteRule = "CASCADE",
            UpdateRule = "NO_ACTION"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<RelationshipInfo>(json, JsonOptions)!;

        Assert.Equal(original.ConstraintName, deserialized.ConstraintName);
        Assert.Equal(original.Direction, deserialized.Direction);
        Assert.Equal(original.FromSchema, deserialized.FromSchema);
        Assert.Equal(original.FromTable, deserialized.FromTable);
        Assert.Equal(original.FromColumn, deserialized.FromColumn);
        Assert.Equal(original.ToSchema, deserialized.ToSchema);
        Assert.Equal(original.ToTable, deserialized.ToTable);
        Assert.Equal(original.ToColumn, deserialized.ToColumn);
        Assert.Equal(original.DeleteRule, deserialized.DeleteRule);
        Assert.Equal(original.UpdateRule, deserialized.UpdateRule);
    }

    [Fact]
    public void IndexInfo_RoundTripsJsonCorrectly()
    {
        var original = new IndexInfo
        {
            IndexName = "IX_Orders_CustomerID",
            IndexType = "NONCLUSTERED",
            IsUnique = false,
            IsPrimaryKey = false,
            KeyColumns = "CustomerID",
            IncludedColumns = "TotalAmount",
            FilterDefinition = "([OrderDate]>='2024-01-01')"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<IndexInfo>(json, JsonOptions)!;

        Assert.Equal(original.IndexName, deserialized.IndexName);
        Assert.Equal(original.IndexType, deserialized.IndexType);
        Assert.Equal(original.IsUnique, deserialized.IsUnique);
        Assert.Equal(original.IsPrimaryKey, deserialized.IsPrimaryKey);
        Assert.Equal(original.KeyColumns, deserialized.KeyColumns);
        Assert.Equal(original.IncludedColumns, deserialized.IncludedColumns);
        Assert.Equal(original.FilterDefinition, deserialized.FilterDefinition);
    }

    [Fact]
    public void IndexInfo_NullFilterDefinition_RoundTripsCorrectly()
    {
        var original = new IndexInfo
        {
            IndexName = "PK_Customers",
            IndexType = "CLUSTERED",
            IsUnique = true,
            IsPrimaryKey = true,
            KeyColumns = "CustomerID",
            IncludedColumns = "",
            FilterDefinition = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<IndexInfo>(json, JsonOptions)!;

        Assert.Null(deserialized.FilterDefinition);
    }

    [Fact]
    public void ColumnSearchResult_RoundTripsJsonCorrectly()
    {
        var original = new ColumnSearchResult
        {
            SchemaName = "dbo",
            TableName = "Customers",
            ColumnName = "Email",
            DataType = "varchar(255)",
            IsNullable = true,
            Description = "Customer email address"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ColumnSearchResult>(json, JsonOptions)!;

        Assert.Equal(original.SchemaName, deserialized.SchemaName);
        Assert.Equal(original.TableName, deserialized.TableName);
        Assert.Equal(original.ColumnName, deserialized.ColumnName);
        Assert.Equal(original.DataType, deserialized.DataType);
        Assert.Equal(original.IsNullable, deserialized.IsNullable);
        Assert.Equal(original.Description, deserialized.Description);
    }

    [Fact]
    public void ColumnSearchResult_NullDescription_RoundTripsCorrectly()
    {
        var original = new ColumnSearchResult
        {
            SchemaName = "sales",
            TableName = "Orders",
            ColumnName = "OrderID",
            DataType = "int",
            IsNullable = false,
            Description = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ColumnSearchResult>(json, JsonOptions)!;

        Assert.Null(deserialized.Description);
    }

    [Fact]
    public void ColumnSummary_RoundTripsJsonCorrectly()
    {
        var original = new ColumnSummary
        {
            Name = "ProductId",
            Type = "int",
            IsNullable = false
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ColumnSummary>(json, JsonOptions)!;

        Assert.Equal(original.Name, deserialized.Name);
        Assert.Equal(original.Type, deserialized.Type);
        Assert.Equal(original.IsNullable, deserialized.IsNullable);
    }

    [Fact]
    public void KeyInfo_RoundTripsJsonCorrectly()
    {
        var original = new KeyInfo
        {
            Name = "PK_Products",
            Columns = new List<string> { "ProductId" }
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<KeyInfo>(json, JsonOptions)!;

        Assert.Equal(original.Name, deserialized.Name);
        Assert.Equal(original.Columns, deserialized.Columns);
    }

    [Fact]
    public void TableSummary_RoundTripsJsonCorrectly()
    {
        var original = new TableSummary
        {
            Columns = new List<ColumnSummary>
            {
                new() { Name = "ProductId", Type = "int", IsNullable = false },
                new() { Name = "ProductName", Type = "nvarchar(200)", IsNullable = false }
            },
            PrimaryKey = new List<string> { "ProductId" },
            ClusteredIndex = new KeyInfo
            {
                Name = "PK_Products",
                Columns = new List<string> { "ProductId" }
            },
            UniqueConstraints = new List<KeyInfo>
            {
                new() { Name = "UQ_ProductName", Columns = new List<string> { "ProductName" } }
            }
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<TableSummary>(json, JsonOptions)!;

        Assert.Equal(2, deserialized.Columns.Count);
        Assert.Equal("ProductId", deserialized.Columns[0].Name);
        Assert.NotNull(deserialized.PrimaryKey);
        Assert.Single(deserialized.PrimaryKey);
        Assert.Equal("ProductId", deserialized.PrimaryKey[0]);
        Assert.NotNull(deserialized.ClusteredIndex);
        Assert.Equal("PK_Products", deserialized.ClusteredIndex.Name);
        Assert.Single(deserialized.UniqueConstraints);
        Assert.Equal("UQ_ProductName", deserialized.UniqueConstraints[0].Name);
    }

    [Fact]
    public void TableSummary_NullOptionalFields_RoundTripsCorrectly()
    {
        var original = new TableSummary
        {
            Columns = new List<ColumnSummary>
            {
                new() { Name = "Col1", Type = "int", IsNullable = false }
            },
            PrimaryKey = null,
            ClusteredIndex = null,
            UniqueConstraints = new List<KeyInfo>()
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<TableSummary>(json, JsonOptions)!;

        Assert.Single(deserialized.Columns);
        Assert.Null(deserialized.PrimaryKey);
        Assert.Null(deserialized.ClusteredIndex);
        Assert.Empty(deserialized.UniqueConstraints);
    }
}
