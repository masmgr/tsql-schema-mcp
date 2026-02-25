using TSqlSchemaMcp.Helpers;
using TSqlSchemaMcp.Tools;
using Xunit;

namespace TSqlSchemaMcp.Tests;

public class ToolSqlRegressionTests
{
    [Fact]
    public void ListTablesSql_AggregatesPartitionRowsByObject()
    {
        Assert.Contains("SUM(rows) AS [RowCount]", TableTools.ListTablesSql);
        Assert.Contains("GROUP BY object_id", TableTools.ListTablesSql);
        Assert.Contains("LEFT JOIN (", TableTools.ListTablesSql);
    }

    [Fact]
    public void ListRelationshipsSql_OrdersByConstraintColumnOrdinal()
    {
        Assert.Contains("fkc.constraint_column_id AS ConstraintColumnOrdinal", RelationshipTools.ListRelationshipsSql);
        Assert.Contains("ORDER BY Direction, ConstraintName, ConstraintColumnOrdinal", RelationshipTools.ListRelationshipsSql);
    }

    [Fact]
    public void DescribeProcedureParamsSql_DoesNotUseUnreliableDefaultMetadataColumns()
    {
        Assert.Contains("CAST(NULL AS BIT) AS HasDefault", ProcedureTools.DescribeProcedureParamsSql);
        Assert.Contains("CAST(NULL AS NVARCHAR(4000)) AS DefaultValue", ProcedureTools.DescribeProcedureParamsSql);
        Assert.DoesNotContain("par.has_default_value", ProcedureTools.DescribeProcedureParamsSql);
        Assert.DoesNotContain("par.default_value", ProcedureTools.DescribeProcedureParamsSql);
    }

    [Fact]
    public void DescribeFunctionParamsSql_DoesNotUseUnreliableDefaultMetadataColumns()
    {
        Assert.Contains("CAST(NULL AS BIT) AS HasDefault", FunctionTools.DescribeFunctionParamsSql);
        Assert.Contains("CAST(NULL AS NVARCHAR(4000)) AS DefaultValue", FunctionTools.DescribeFunctionParamsSql);
        Assert.DoesNotContain("par.has_default_value", FunctionTools.DescribeFunctionParamsSql);
        Assert.DoesNotContain("par.default_value", FunctionTools.DescribeFunctionParamsSql);
    }

    [Fact]
    public void ListTablesSql_IncludesTablesAndViewsUnion()
    {
        Assert.Contains("UNION ALL", TableTools.ListTablesSql);
        Assert.Contains("sys.tables t", TableTools.ListTablesSql);
        Assert.Contains("sys.views v", TableTools.ListTablesSql);
    }

    [Fact]
    public void ListTablesSql_IncludesExtendedProperties()
    {
        Assert.Contains("sys.extended_properties ep", TableTools.ListTablesSql);
        Assert.Contains("MS_Description", TableTools.ListTablesSql);
    }

    [Fact]
    public void ListRelationshipsSql_IncludesBothDirections()
    {
        Assert.Contains("'Outgoing'", RelationshipTools.ListRelationshipsSql);
        Assert.Contains("'Incoming'", RelationshipTools.ListRelationshipsSql);
    }

    [Fact]
    public void DescribeFunctionParamsSql_FiltersToFunctionTypes()
    {
        Assert.Contains("o.type IN ('FN', 'IF', 'TF')", FunctionTools.DescribeFunctionParamsSql);
    }

    [Fact]
    public void DescribeFunctionParamsSql_ExcludesReturnParameter()
    {
        Assert.Contains("par.parameter_id > 0", FunctionTools.DescribeFunctionParamsSql);
    }

    [Fact]
    public void DescribeTableColumnsSql_SelectsNameTypeNullable()
    {
        Assert.Contains("c.name AS Name", TableTools.DescribeTableColumnsSql);
        Assert.Contains("AS Type", TableTools.DescribeTableColumnsSql);
        Assert.Contains("c.is_nullable AS IsNullable", TableTools.DescribeTableColumnsSql);
    }

    [Fact]
    public void DescribeTableColumnsSql_SupportsTablesAndViews()
    {
        Assert.Contains("o.type IN ('U', 'V')", TableTools.DescribeTableColumnsSql);
    }

    [Fact]
    public void DescribeTableConstraintsSql_IncludesPrimaryKeyAndUniqueAndClustered()
    {
        Assert.Contains("i.is_primary_key", TableTools.DescribeTableConstraintsSql);
        Assert.Contains("i.is_unique", TableTools.DescribeTableConstraintsSql);
        Assert.Contains("i.type = 1", TableTools.DescribeTableConstraintsSql);
    }

    [Fact]
    public void DescribeTableConstraintsSql_ExcludesIncludedColumns()
    {
        Assert.Contains("ic.is_included_column = 0", TableTools.DescribeTableConstraintsSql);
    }

    [Fact]
    public void DescribeColumnsSql_IncludesDetailedColumnInfo()
    {
        Assert.Contains("c.is_identity AS IsIdentity", TableTools.DescribeColumnsSql);
        Assert.Contains("c.is_computed AS IsComputed", TableTools.DescribeColumnsSql);
        Assert.Contains("dc.definition AS DefaultValue", TableTools.DescribeColumnsSql);
        Assert.Contains("MS_Description", TableTools.DescribeColumnsSql);
    }

    [Fact]
    public void DescribeViewSql_JoinsSqlModules()
    {
        Assert.Contains("sys.sql_modules m", ViewTools.DescribeViewSql);
        Assert.Contains("sys.views v", ViewTools.DescribeViewSql);
        Assert.Contains("IsSchemaBound", ViewTools.DescribeViewSql);
    }

    [Fact]
    public void ListTriggersSql_FiltersToTableTriggers()
    {
        Assert.Contains("tr.parent_class = 1", TriggerTools.ListTriggersSql);
    }

    [Fact]
    public void ListTriggersSql_IncludesEventDetection()
    {
        Assert.Contains("ExecIsInsertTrigger", TriggerTools.ListTriggersSql);
        Assert.Contains("ExecIsUpdateTrigger", TriggerTools.ListTriggersSql);
        Assert.Contains("ExecIsDeleteTrigger", TriggerTools.ListTriggersSql);
    }

    [Fact]
    public void DescribeTriggerSql_IncludesDefinition()
    {
        Assert.Contains("m.definition", TriggerTools.DescribeTriggerSql);
        Assert.Contains("sys.sql_modules m", TriggerTools.DescribeTriggerSql);
    }

    [Fact]
    public void GetObjectDefinitionSql_SupportedTypes()
    {
        Assert.Contains("'V', 'P', 'FN', 'IF', 'TF', 'TR'", ObjectDefinitionTools.GetObjectDefinitionSql);
    }

    [Fact]
    public void GetObjectDefinitionSql_JoinsSqlModules()
    {
        Assert.Contains("sys.sql_modules m", ObjectDefinitionTools.GetObjectDefinitionSql);
        Assert.Contains("sys.objects o", ObjectDefinitionTools.GetObjectDefinitionSql);
    }

    [Fact]
    public void CountRelationshipsSql_CountsBothDirections()
    {
        Assert.Contains("sys.foreign_keys fk", RelationshipTools.CountRelationshipsSql);
        Assert.Contains("parent_object_id", RelationshipTools.CountRelationshipsSql);
        Assert.Contains("referenced_object_id", RelationshipTools.CountRelationshipsSql);
    }

    [Fact]
    public void CountRelationshipsSql_OrdersByIncomingCountDescending()
    {
        Assert.Contains("ORDER BY IncomingCount DESC", RelationshipTools.CountRelationshipsSql);
    }

    [Fact]
    public void CountRelationshipsSql_SupportsSchemAndKeywordFilters()
    {
        Assert.Contains("@Schema IS NULL OR s.name = @Schema", RelationshipTools.CountRelationshipsSql);
        Assert.Contains("@Keyword IS NULL OR t.name LIKE", RelationshipTools.CountRelationshipsSql);
    }

    [Fact]
    public void CountRelationshipsSql_SupportsMinCountFilter()
    {
        Assert.Contains("@MinCount IS NULL OR", RelationshipTools.CountRelationshipsSql);
    }

    [Fact]
    public void ReferencedObjectsSql_QueriesSqlExpressionDependencies()
    {
        Assert.Contains("sys.sql_expression_dependencies d", DependencySql.ReferencedObjectsSql);
        Assert.Contains("OBJECT_OR_COLUMN", DependencySql.ReferencedObjectsSql);
        Assert.Contains("referenced_minor_id = 0", DependencySql.ReferencedObjectsSql);
    }

    [Fact]
    public void ReferencedObjectsSql_UsesDistinct()
    {
        Assert.Contains("SELECT DISTINCT", DependencySql.ReferencedObjectsSql);
    }

    [Fact]
    public void ReferencedObjectsSql_MapsObjectTypes()
    {
        Assert.Contains("'USER_TABLE'", DependencySql.ReferencedObjectsSql);
        Assert.Contains("'VIEW'", DependencySql.ReferencedObjectsSql);
        Assert.Contains("'PROCEDURE'", DependencySql.ReferencedObjectsSql);
        Assert.Contains("'SCALAR_FUNCTION'", DependencySql.ReferencedObjectsSql);
    }
}
