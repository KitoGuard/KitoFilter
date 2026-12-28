-- Read-only ORIGINAL-SCHEMA profile snapshot. Metadata/row-count estimates only,
-- never actual player rows, credentials, SQL definitions, licenses or keys.
-- Row-count metadata is NOT a cryptographic full-data proof; READ_ONLY enforcement,
-- authorized backup checksums and actual restore/CHECKDB evidence are separate gates.
-- Explicit binary query projection handles differing ACCOUNT/SHARD collations without changing either DB.
SET NOCOUNT ON;
IF DB_NAME()<>N'KitoFilter_Test' OR COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51180, 'Wrong isolated product DB/instance.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'KitoFilter.Runbook' AND CONVERT(nvarchar(128),value)=N'2026-12-28-isolated-fixture')
    THROW 51181, 'Isolated product-DB marker required.', 1;
IF (SELECT COUNT(*) FROM sys.databases WHERE name IN(N'SRO_VT_ACCOUNT',N'SRO_VT_SHARD') AND state=0 AND is_read_only=1)<>2
    THROW 51182, 'Both original-schema copies must stay online/read-only.', 1;
IF EXISTS(SELECT 1 FROM SRO_VT_ACCOUNT.sys.tables WHERE name=N'KitoFilterRunbookProbe')
 OR EXISTS(SELECT 1 FROM SRO_VT_SHARD.sys.tables WHERE name=N'KitoFilterRunbookProbe')
    THROW 51183, 'This is a fixture DB, not an original-schema acceptance profile.', 1;
IF NOT EXISTS(SELECT 1 FROM SRO_VT_ACCOUNT.sys.tables WHERE is_ms_shipped=0)
 OR NOT EXISTS(SELECT 1 FROM SRO_VT_SHARD.sys.tables WHERE is_ms_shipped=0)
    THROW 51184, 'Empty game DBs are not original schemas.', 1;
SELECT name,collation_name,state_desc,is_read_only FROM sys.databases
WHERE name IN(N'SRO_VT_ACCOUNT',N'SRO_VT_SHARD') ORDER BY name;
SELECT DatabaseName,SchemaName,TableName,EstimatedRows FROM
(
 SELECT N'SRO_VT_ACCOUNT' AS DatabaseName,s.name COLLATE Latin1_General_100_BIN2 AS SchemaName,t.name COLLATE Latin1_General_100_BIN2 AS TableName,
        COALESCE((SELECT SUM(p.rows) FROM SRO_VT_ACCOUNT.sys.partitions p WHERE p.object_id=t.object_id AND p.index_id IN(0,1)),0) AS EstimatedRows
 FROM SRO_VT_ACCOUNT.sys.tables t JOIN SRO_VT_ACCOUNT.sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0
 UNION ALL
 SELECT N'SRO_VT_SHARD',s.name COLLATE Latin1_General_100_BIN2,t.name COLLATE Latin1_General_100_BIN2,
        COALESCE((SELECT SUM(p.rows) FROM SRO_VT_SHARD.sys.partitions p WHERE p.object_id=t.object_id AND p.index_id IN(0,1)),0)
 FROM SRO_VT_SHARD.sys.tables t JOIN SRO_VT_SHARD.sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0
) AS tables ORDER BY DatabaseName,SchemaName,TableName;
SELECT DatabaseName,SchemaName,TableName,ColumnId,ColumnName,TypeName,MaxLength,PrecisionValue,ScaleValue,IsNullable,IsIdentity,CollationName FROM
(
 SELECT N'SRO_VT_ACCOUNT' AS DatabaseName,s.name COLLATE Latin1_General_100_BIN2 AS SchemaName,t.name COLLATE Latin1_General_100_BIN2 AS TableName,c.column_id AS ColumnId,c.name COLLATE Latin1_General_100_BIN2 AS ColumnName,
        ty.name COLLATE Latin1_General_100_BIN2 AS TypeName,c.max_length AS MaxLength,c.precision AS PrecisionValue,c.scale AS ScaleValue,c.is_nullable AS IsNullable,c.is_identity AS IsIdentity,c.collation_name COLLATE Latin1_General_100_BIN2 AS CollationName
 FROM SRO_VT_ACCOUNT.sys.tables t JOIN SRO_VT_ACCOUNT.sys.schemas s ON s.schema_id=t.schema_id
 JOIN SRO_VT_ACCOUNT.sys.columns c ON c.object_id=t.object_id JOIN SRO_VT_ACCOUNT.sys.types ty ON ty.user_type_id=c.user_type_id WHERE t.is_ms_shipped=0
 UNION ALL
 SELECT N'SRO_VT_SHARD',s.name COLLATE Latin1_General_100_BIN2,t.name COLLATE Latin1_General_100_BIN2,c.column_id,c.name COLLATE Latin1_General_100_BIN2,ty.name COLLATE Latin1_General_100_BIN2,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity,c.collation_name
 FROM SRO_VT_SHARD.sys.tables t JOIN SRO_VT_SHARD.sys.schemas s ON s.schema_id=t.schema_id
 JOIN SRO_VT_SHARD.sys.columns c ON c.object_id=t.object_id JOIN SRO_VT_SHARD.sys.types ty ON ty.user_type_id=c.user_type_id WHERE t.is_ms_shipped=0
) AS columns ORDER BY DatabaseName,SchemaName,TableName,ColumnId;
SELECT DatabaseName,ConstraintName,IsDisabled,IsNotTrusted FROM
(
 SELECT N'SRO_VT_ACCOUNT' AS DatabaseName,name COLLATE Latin1_General_100_BIN2 AS ConstraintName,is_disabled AS IsDisabled,is_not_trusted AS IsNotTrusted FROM SRO_VT_ACCOUNT.sys.foreign_keys
 UNION ALL SELECT N'SRO_VT_SHARD',name COLLATE Latin1_General_100_BIN2,is_disabled,is_not_trusted FROM SRO_VT_SHARD.sys.foreign_keys
) AS constraints ORDER BY DatabaseName,ConstraintName;
SELECT ProbeId,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(varbinary(max),Payload)),2) AS UnrelatedProductProbeHash FROM dbo.KitoFilterRunbookKeep ORDER BY ProbeId;
