using TSqlSchemaMcp.Models;
using Xunit;

namespace TSqlSchemaMcp.Tests.Models;

public class ModelDefaultsTests
{
    [Fact]
    public void TableInfo_DefaultValues_AreCorrect()
    {
        var info = new TableInfo();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.TableName);
        Assert.Equal("", info.TableType);
        Assert.Equal(0, info.RowCount);
        Assert.Null(info.Description);
    }

    [Fact]
    public void ColumnInfo_DefaultValues_AreCorrect()
    {
        var info = new ColumnInfo();

        Assert.Equal("", info.ColumnName);
        Assert.Equal(0, info.OrdinalPosition);
        Assert.Equal("", info.DataType);
        Assert.False(info.IsNullable);
        Assert.False(info.IsPrimaryKey);
        Assert.False(info.IsIdentity);
        Assert.False(info.IsComputed);
        Assert.Null(info.DefaultValue);
        Assert.Null(info.ComputedDefinition);
        Assert.Null(info.Description);
    }

    [Fact]
    public void RelationshipInfo_DefaultValues_AreCorrect()
    {
        var info = new RelationshipInfo();

        Assert.Equal("", info.ConstraintName);
        Assert.Equal("", info.Direction);
        Assert.Equal("", info.FromSchema);
        Assert.Equal("", info.FromTable);
        Assert.Equal("", info.FromColumn);
        Assert.Equal("", info.ToSchema);
        Assert.Equal("", info.ToTable);
        Assert.Equal("", info.ToColumn);
        Assert.Equal("", info.DeleteRule);
        Assert.Equal("", info.UpdateRule);
    }

    [Fact]
    public void IndexInfo_DefaultValues_AreCorrect()
    {
        var info = new IndexInfo();

        Assert.Equal("", info.IndexName);
        Assert.Equal("", info.IndexType);
        Assert.False(info.IsUnique);
        Assert.False(info.IsPrimaryKey);
        Assert.Equal("", info.KeyColumns);
        Assert.Equal("", info.IncludedColumns);
        Assert.Null(info.FilterDefinition);
    }

    [Fact]
    public void ColumnSearchResult_DefaultValues_AreCorrect()
    {
        var info = new ColumnSearchResult();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.TableName);
        Assert.Equal("", info.ColumnName);
        Assert.Equal("", info.DataType);
        Assert.False(info.IsNullable);
        Assert.Null(info.Description);
    }

    [Fact]
    public void ProcedureInfo_DefaultValues_AreCorrect()
    {
        var info = new ProcedureInfo();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.ProcedureName);
        Assert.Equal(default, info.CreateDate);
        Assert.Equal(default, info.ModifyDate);
        Assert.Null(info.Description);
    }

    [Fact]
    public void FunctionInfo_DefaultValues_AreCorrect()
    {
        var info = new FunctionInfo();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.FunctionName);
        Assert.Equal("", info.FunctionType);
        Assert.Equal("", info.ReturnType);
        Assert.Equal(default, info.CreateDate);
        Assert.Equal(default, info.ModifyDate);
        Assert.Null(info.Description);
    }

    [Fact]
    public void ParameterInfo_DefaultValues_AreCorrect()
    {
        var info = new ParameterInfo();

        Assert.Equal("", info.ParameterName);
        Assert.Equal(0, info.OrdinalPosition);
        Assert.Equal("", info.DataType);
        Assert.False(info.IsOutput);
        Assert.Null(info.HasDefault);
        Assert.Null(info.DefaultValue);
        Assert.Null(info.Description);
    }

    [Fact]
    public void FunctionColumnInfo_DefaultValues_AreCorrect()
    {
        var info = new FunctionColumnInfo();

        Assert.Equal("", info.ColumnName);
        Assert.Equal(0, info.OrdinalPosition);
        Assert.Equal("", info.DataType);
        Assert.False(info.IsNullable);
    }

    [Fact]
    public void FunctionDetailResult_DefaultValues_AreCorrect()
    {
        var result = new FunctionDetailResult();

        Assert.Equal("", result.SchemaName);
        Assert.Equal("", result.FunctionName);
        Assert.Equal("", result.FunctionType);
        Assert.Equal("", result.ReturnType);
        Assert.Null(result.Description);
        Assert.NotNull(result.Parameters);
        Assert.Empty(result.Parameters);
        Assert.Null(result.Columns);
        Assert.NotNull(result.Dependencies);
        Assert.Empty(result.Dependencies);
    }

    [Fact]
    public void ColumnSummary_DefaultValues_AreCorrect()
    {
        var info = new ColumnSummary();

        Assert.Equal("", info.Name);
        Assert.Equal("", info.Type);
        Assert.False(info.IsNullable);
    }

    [Fact]
    public void KeyInfo_DefaultValues_AreCorrect()
    {
        var info = new KeyInfo();

        Assert.Equal("", info.Name);
        Assert.NotNull(info.Columns);
        Assert.Empty(info.Columns);
    }

    [Fact]
    public void TableSummary_DefaultValues_AreCorrect()
    {
        var result = new TableSummary();

        Assert.NotNull(result.Columns);
        Assert.Empty(result.Columns);
        Assert.Null(result.PrimaryKey);
        Assert.Null(result.ClusteredIndex);
        Assert.NotNull(result.UniqueConstraints);
        Assert.Empty(result.UniqueConstraints);
    }

    [Fact]
    public void SchemaInfo_DefaultValues_AreCorrect()
    {
        var info = new SchemaInfo();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.SchemaOwner);
    }

    [Fact]
    public void ViewDefinitionInfo_DefaultValues_AreCorrect()
    {
        var info = new ViewDefinitionInfo();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.ViewName);
        Assert.Equal(default, info.CreateDate);
        Assert.Equal(default, info.ModifyDate);
        Assert.False(info.IsSchemabound);
        Assert.Null(info.Definition);
        Assert.NotNull(info.Dependencies);
        Assert.Empty(info.Dependencies);
    }

    [Fact]
    public void TriggerInfo_DefaultValues_AreCorrect()
    {
        var info = new TriggerInfo();

        Assert.Equal("", info.TriggerName);
        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.TableName);
        Assert.Equal("", info.TriggerType);
        Assert.Equal("", info.Events);
        Assert.False(info.IsEnabled);
    }

    [Fact]
    public void TriggerDetailInfo_DefaultValues_AreCorrect()
    {
        var info = new TriggerDetailInfo();

        Assert.Equal("", info.TriggerName);
        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.TableName);
        Assert.Equal("", info.TriggerType);
        Assert.Equal("", info.Events);
        Assert.False(info.IsEnabled);
        Assert.Null(info.Definition);
        Assert.NotNull(info.Dependencies);
        Assert.Empty(info.Dependencies);
    }

    [Fact]
    public void ObjectDefinitionInfo_DefaultValues_AreCorrect()
    {
        var info = new ObjectDefinitionInfo();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.ObjectName);
        Assert.Equal("", info.ObjectType);
        Assert.Null(info.Definition);
    }

    [Fact]
    public void RelationshipCount_DefaultValues_AreCorrect()
    {
        var info = new RelationshipCount();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.TableName);
        Assert.Equal(0, info.OutgoingCount);
        Assert.Equal(0, info.IncomingCount);
        Assert.Equal(0, info.TotalCount);
    }

    [Fact]
    public void ReferencedObject_DefaultValues_AreCorrect()
    {
        var info = new ReferencedObject();

        Assert.Equal("", info.SchemaName);
        Assert.Equal("", info.ObjectName);
        Assert.Equal("", info.ObjectType);
    }

    [Fact]
    public void ProcedureDetailResult_DefaultValues_AreCorrect()
    {
        var result = new ProcedureDetailResult();

        Assert.Equal("", result.SchemaName);
        Assert.Equal("", result.ProcedureName);
        Assert.Null(result.Description);
        Assert.NotNull(result.Parameters);
        Assert.Empty(result.Parameters);
        Assert.NotNull(result.Dependencies);
        Assert.Empty(result.Dependencies);
    }
}
