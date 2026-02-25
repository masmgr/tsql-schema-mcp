namespace TSqlSchemaMcp.Helpers;

internal static class DependencySql
{
    internal const string ReferencedObjectsSql = """
        SELECT DISTINCT
            ISNULL(d.referenced_schema_name, SCHEMA_NAME(o.schema_id))
                             AS SchemaName,
            d.referenced_entity_name AS ObjectName,
            CASE
                WHEN ro.type = 'U'  THEN 'USER_TABLE'
                WHEN ro.type = 'V'  THEN 'VIEW'
                WHEN ro.type = 'P'  THEN 'PROCEDURE'
                WHEN ro.type = 'FN' THEN 'SCALAR_FUNCTION'
                WHEN ro.type = 'IF' THEN 'INLINE_TABLE_VALUED_FUNCTION'
                WHEN ro.type = 'TF' THEN 'TABLE_VALUED_FUNCTION'
                WHEN ro.type = 'TR' THEN 'TRIGGER'
                WHEN ro.type IS NOT NULL THEN RTRIM(ro.type)
                ELSE 'UNKNOWN'
            END              AS ObjectType
        FROM sys.sql_expression_dependencies d
        INNER JOIN sys.objects o ON d.referencing_id = o.object_id
        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
        LEFT JOIN sys.objects ro ON d.referenced_id = ro.object_id
        WHERE o.name = @ObjectName
          AND s.name = @SchemaName
          AND d.referenced_class_desc = 'OBJECT_OR_COLUMN'
          AND d.referenced_minor_id = 0
        ORDER BY SchemaName, ObjectName
        """;
}
