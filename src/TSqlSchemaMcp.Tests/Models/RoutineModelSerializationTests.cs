using System.Text.Json;
using TSqlSchemaMcp.Models;
using Xunit;

namespace TSqlSchemaMcp.Tests.Models;

public class RoutineModelSerializationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    [Fact]
    public void ProcedureInfo_RoundTripsJsonCorrectly()
    {
        var original = new ProcedureInfo
        {
            SchemaName = "dbo",
            ProcedureName = "GetOrdersByCustomer",
            CreateDate = new DateTime(2024, 1, 15, 10, 30, 0),
            ModifyDate = new DateTime(2024, 6, 20, 14, 0, 0),
            Description = "Retrieves orders for a specific customer"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ProcedureInfo>(json, JsonOptions)!;

        Assert.Equal(original.SchemaName, deserialized.SchemaName);
        Assert.Equal(original.ProcedureName, deserialized.ProcedureName);
        Assert.Equal(original.CreateDate, deserialized.CreateDate);
        Assert.Equal(original.ModifyDate, deserialized.ModifyDate);
        Assert.Equal(original.Description, deserialized.Description);
    }

    [Fact]
    public void ProcedureInfo_NullDescription_RoundTripsCorrectly()
    {
        var original = new ProcedureInfo
        {
            SchemaName = "dbo",
            ProcedureName = "RefreshCache",
            CreateDate = new DateTime(2024, 3, 1),
            ModifyDate = new DateTime(2024, 3, 1),
            Description = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ProcedureInfo>(json, JsonOptions)!;

        Assert.Null(deserialized.Description);
    }

    [Fact]
    public void FunctionInfo_ScalarFunction_RoundTripsJsonCorrectly()
    {
        var original = new FunctionInfo
        {
            SchemaName = "dbo",
            FunctionName = "CalculateTotal",
            FunctionType = "SCALAR",
            ReturnType = "decimal(18,2)",
            CreateDate = new DateTime(2024, 2, 10),
            ModifyDate = new DateTime(2024, 5, 15),
            Description = "Calculates order total with tax"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionInfo>(json, JsonOptions)!;

        Assert.Equal(original.SchemaName, deserialized.SchemaName);
        Assert.Equal(original.FunctionName, deserialized.FunctionName);
        Assert.Equal(original.FunctionType, deserialized.FunctionType);
        Assert.Equal(original.ReturnType, deserialized.ReturnType);
        Assert.Equal(original.CreateDate, deserialized.CreateDate);
        Assert.Equal(original.ModifyDate, deserialized.ModifyDate);
        Assert.Equal(original.Description, deserialized.Description);
    }

    [Fact]
    public void FunctionInfo_TableValuedFunction_RoundTripsJsonCorrectly()
    {
        var original = new FunctionInfo
        {
            SchemaName = "sales",
            FunctionName = "GetCustomerOrders",
            FunctionType = "INLINE_TABLE_VALUED",
            ReturnType = "TABLE",
            CreateDate = new DateTime(2024, 4, 1),
            ModifyDate = new DateTime(2024, 4, 1),
            Description = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionInfo>(json, JsonOptions)!;

        Assert.Equal("INLINE_TABLE_VALUED", deserialized.FunctionType);
        Assert.Equal("TABLE", deserialized.ReturnType);
        Assert.Null(deserialized.Description);
    }

    [Fact]
    public void ParameterInfo_InputParameter_RoundTripsJsonCorrectly()
    {
        var original = new ParameterInfo
        {
            ParameterName = "@CustomerID",
            OrdinalPosition = 1,
            DataType = "int",
            IsOutput = false,
            HasDefault = false,
            DefaultValue = null,
            Description = "The customer identifier"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ParameterInfo>(json, JsonOptions)!;

        Assert.Equal(original.ParameterName, deserialized.ParameterName);
        Assert.Equal(original.OrdinalPosition, deserialized.OrdinalPosition);
        Assert.Equal(original.DataType, deserialized.DataType);
        Assert.Equal(original.IsOutput, deserialized.IsOutput);
        Assert.Equal(original.HasDefault, deserialized.HasDefault);
        Assert.Equal(original.DefaultValue, deserialized.DefaultValue);
        Assert.Equal(original.Description, deserialized.Description);
    }

    [Fact]
    public void ParameterInfo_OutputParameter_RoundTripsJsonCorrectly()
    {
        var original = new ParameterInfo
        {
            ParameterName = "@TotalAmount",
            OrdinalPosition = 2,
            DataType = "decimal(18,2)",
            IsOutput = true,
            HasDefault = false,
            DefaultValue = null,
            Description = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ParameterInfo>(json, JsonOptions)!;

        Assert.True(deserialized.IsOutput);
        Assert.Null(deserialized.Description);
    }

    [Fact]
    public void ParameterInfo_WithDefault_RoundTripsJsonCorrectly()
    {
        var original = new ParameterInfo
        {
            ParameterName = "@PageSize",
            OrdinalPosition = 3,
            DataType = "int",
            IsOutput = false,
            HasDefault = true,
            DefaultValue = "50",
            Description = "Number of records per page"
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<ParameterInfo>(json, JsonOptions)!;

        Assert.True(deserialized.HasDefault == true);
        Assert.Equal("50", deserialized.DefaultValue);
    }

    [Fact]
    public void FunctionDetailResult_WithParameters_RoundTripsJsonCorrectly()
    {
        var original = new FunctionDetailResult
        {
            SchemaName = "dbo",
            FunctionName = "CalculateTotal",
            FunctionType = "SCALAR",
            ReturnType = "decimal(18,2)",
            Description = "Calculates order total",
            Parameters = new List<ParameterInfo>
            {
                new()
                {
                    ParameterName = "@OrderID",
                    OrdinalPosition = 1,
                    DataType = "int",
                    IsOutput = false,
                    HasDefault = false,
                    DefaultValue = null,
                    Description = "The order identifier"
                },
                new()
                {
                    ParameterName = "@IncludeTax",
                    OrdinalPosition = 2,
                    DataType = "bit",
                    IsOutput = false,
                    HasDefault = true,
                    DefaultValue = "1",
                    Description = null
                }
            }
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionDetailResult>(json, JsonOptions)!;

        Assert.Equal(original.SchemaName, deserialized.SchemaName);
        Assert.Equal(original.FunctionName, deserialized.FunctionName);
        Assert.Equal(original.FunctionType, deserialized.FunctionType);
        Assert.Equal(original.ReturnType, deserialized.ReturnType);
        Assert.Equal(original.Description, deserialized.Description);
        Assert.Equal(2, deserialized.Parameters.Count);
        Assert.Equal("@OrderID", deserialized.Parameters[0].ParameterName);
        Assert.Equal("@IncludeTax", deserialized.Parameters[1].ParameterName);
    }

    [Fact]
    public void FunctionDetailResult_EmptyParameters_RoundTripsJsonCorrectly()
    {
        var original = new FunctionDetailResult
        {
            SchemaName = "dbo",
            FunctionName = "GetCurrentTimestamp",
            FunctionType = "SCALAR",
            ReturnType = "datetime2(7)",
            Description = null,
            Parameters = new List<ParameterInfo>()
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionDetailResult>(json, JsonOptions)!;

        Assert.Empty(deserialized.Parameters);
        Assert.Null(deserialized.Description);
        Assert.Null(deserialized.Columns);
    }

    [Fact]
    public void FunctionColumnInfo_RoundTripsJsonCorrectly()
    {
        var original = new FunctionColumnInfo
        {
            ColumnName = "OrderID",
            OrdinalPosition = 1,
            DataType = "int",
            IsNullable = false
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionColumnInfo>(json, JsonOptions)!;

        Assert.Equal(original.ColumnName, deserialized.ColumnName);
        Assert.Equal(original.OrdinalPosition, deserialized.OrdinalPosition);
        Assert.Equal(original.DataType, deserialized.DataType);
        Assert.Equal(original.IsNullable, deserialized.IsNullable);
    }

    [Fact]
    public void FunctionDetailResult_WithColumns_RoundTripsJsonCorrectly()
    {
        var original = new FunctionDetailResult
        {
            SchemaName = "dbo",
            FunctionName = "GetCustomerOrders",
            FunctionType = "INLINE_TABLE_VALUED",
            ReturnType = "TABLE",
            Description = "Returns orders for a customer",
            Parameters = new List<ParameterInfo>
            {
                new()
                {
                    ParameterName = "@CustomerID",
                    OrdinalPosition = 1,
                    DataType = "int",
                    IsOutput = false,
                    HasDefault = false,
                    DefaultValue = null,
                    Description = null
                }
            },
            Columns = new List<FunctionColumnInfo>
            {
                new()
                {
                    ColumnName = "OrderID",
                    OrdinalPosition = 1,
                    DataType = "int",
                    IsNullable = false
                },
                new()
                {
                    ColumnName = "OrderDate",
                    OrdinalPosition = 2,
                    DataType = "datetime2(7)",
                    IsNullable = false
                },
                new()
                {
                    ColumnName = "TotalAmount",
                    OrdinalPosition = 3,
                    DataType = "decimal(18,2)",
                    IsNullable = true
                }
            }
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionDetailResult>(json, JsonOptions)!;

        Assert.Equal("INLINE_TABLE_VALUED", deserialized.FunctionType);
        Assert.Equal("TABLE", deserialized.ReturnType);
        Assert.Single(deserialized.Parameters);
        Assert.NotNull(deserialized.Columns);
        Assert.Equal(3, deserialized.Columns.Count);
        Assert.Equal("OrderID", deserialized.Columns[0].ColumnName);
        Assert.Equal("OrderDate", deserialized.Columns[1].ColumnName);
        Assert.Equal("TotalAmount", deserialized.Columns[2].ColumnName);
        Assert.True(deserialized.Columns[2].IsNullable);
    }

    [Fact]
    public void FunctionDetailResult_ScalarFunction_NullColumns_RoundTripsJsonCorrectly()
    {
        var original = new FunctionDetailResult
        {
            SchemaName = "dbo",
            FunctionName = "CalculateDiscount",
            FunctionType = "SCALAR",
            ReturnType = "decimal(10,2)",
            Description = null,
            Parameters = new List<ParameterInfo>(),
            Columns = null
        };

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<FunctionDetailResult>(json, JsonOptions)!;

        Assert.Equal("SCALAR", deserialized.FunctionType);
        Assert.Null(deserialized.Columns);
    }
}
