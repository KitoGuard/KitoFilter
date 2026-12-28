-- READ-ONLY operator inspection on an AUTHORIZED STAGING shard DB, not a live customer DB.
-- AGENT.md §9: discover actual _RefGameGuides/_RefWebInterface schema before designing a replacement.
-- No guessed dbo schema, vendor columns, inserts, updates, deletes, sample URLs or credentials.
SET NOCOUNT ON;
SELECT DB_NAME() AS InspectedDatabase, CONVERT(nvarchar(128),SERVERPROPERTY('ProductVersion')) AS SqlVersion;

SELECT s.name AS SchemaName,t.name AS TableName,t.object_id AS ObjectId
FROM sys.tables AS t JOIN sys.schemas AS s ON s.schema_id=t.schema_id
WHERE t.name IN(N'_RefGameGuides',N'_RefWebInterface')
ORDER BY s.name,t.name;

SELECT s.name AS SchemaName,t.name AS TableName,c.column_id AS Ordinal,c.name AS ColumnName,
       ty.name AS SqlType,c.max_length AS MaxBytes,c.precision,c.scale,c.is_nullable,c.is_identity,c.collation_name
FROM sys.tables AS t JOIN sys.schemas AS s ON s.schema_id=t.schema_id
JOIN sys.columns AS c ON c.object_id=t.object_id JOIN sys.types AS ty ON ty.user_type_id=c.user_type_id
WHERE t.name IN(N'_RefGameGuides',N'_RefWebInterface')
ORDER BY s.name,t.name,c.column_id;

SELECT fk.name AS ForeignKeyName,ps.name AS ParentSchema,pt.name AS ParentTable,pc.name AS ParentColumn,
       rs.name AS ReferencedSchema,rt.name AS ReferencedTable,rc.name AS ReferencedColumn,
       fk.is_disabled,fk.is_not_trusted
FROM sys.foreign_keys AS fk
JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id=fk.object_id
JOIN sys.tables AS pt ON pt.object_id=fkc.parent_object_id JOIN sys.schemas AS ps ON ps.schema_id=pt.schema_id
JOIN sys.columns AS pc ON pc.object_id=pt.object_id AND pc.column_id=fkc.parent_column_id
JOIN sys.tables AS rt ON rt.object_id=fkc.referenced_object_id JOIN sys.schemas AS rs ON rs.schema_id=rt.schema_id
JOIN sys.columns AS rc ON rc.object_id=rt.object_id AND rc.column_id=fkc.referenced_column_id
WHERE pt.name IN(N'_RefGameGuides',N'_RefWebInterface') OR rt.name IN(N'_RefGameGuides',N'_RefWebInterface')
ORDER BY fk.name,fkc.constraint_column_id;

SELECT s.name AS SchemaName,t.name AS TableName,i.name AS IndexName,i.is_unique,i.is_primary_key,
       ic.key_ordinal,c.name AS ColumnName,ic.is_included_column
FROM sys.tables AS t JOIN sys.schemas AS s ON s.schema_id=t.schema_id
JOIN sys.indexes AS i ON i.object_id=t.object_id JOIN sys.index_columns AS ic ON ic.object_id=t.object_id AND ic.index_id=i.index_id
JOIN sys.columns AS c ON c.object_id=t.object_id AND c.column_id=ic.column_id
WHERE t.name IN(N'_RefGameGuides',N'_RefWebInterface')
ORDER BY s.name,t.name,i.index_id,ic.key_ordinal;

-- A zero-row table-discovery result means ABSENT in this inspected DB only, not absent in every vSRO version.
-- URL representation/sample data/client display must be checked by an authorized staging operator next,
-- using discovered columns and redacted exports. This script intentionally emits metadata only.
