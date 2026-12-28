-- Read-only, deterministic baseline for the three fresh runbook fixture DBs.
-- Only fixture hashes + metadata, never passwords, license keys or player data.
SET NOCOUNT ON;
IF DB_NAME()<>N'KitoFilter_Test' OR COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51110, 'Wrong test DB/instance.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'KitoFilter.Runbook' AND CONVERT(nvarchar(128),value)=N'2026-12-28-isolated-fixture')
    THROW 51111, 'The isolated fixture marker is required.', 1;
IF (SELECT COUNT(*) FROM SRO_VT_ACCOUNT.dbo.KitoFilterRunbookProbe)<>1
 OR (SELECT COUNT(*) FROM SRO_VT_SHARD.dbo.KitoFilterRunbookProbe)<>1
 OR (SELECT COUNT(*) FROM dbo.KitoFilterRunbookKeep)<>1
    THROW 51112, 'An isolation probe is missing/changed.', 1;
IF EXISTS(SELECT 1 FROM SRO_VT_ACCOUNT.sys.tables WHERE name<>N'KitoFilterRunbookProbe')
 OR EXISTS(SELECT 1 FROM SRO_VT_SHARD.sys.tables WHERE name<>N'KitoFilterRunbookProbe')
    THROW 51113, 'Fresh fixture profile contains unexpected game-DB objects; use the separate restored-schema workflow.', 1;
IF EXISTS(SELECT 1 FROM sys.databases WHERE name IN(N'SRO_VT_ACCOUNT',N'SRO_VT_SHARD') AND is_read_only<>1)
    THROW 51114, 'Both fixture game DBs must stay read-only.', 1;
SELECT DatabaseName,ProbeId,ProbeHash,IsReadOnly FROM
(
 SELECT N'SRO_VT_ACCOUNT' AS DatabaseName,ProbeId,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(varbinary(max),Payload)),2) AS ProbeHash,
        CASE WHEN CONVERT(nvarchar(32),DATABASEPROPERTYEX(N'SRO_VT_ACCOUNT','Updateability'))=N'READ_ONLY' THEN 1 ELSE 0 END AS IsReadOnly
 FROM SRO_VT_ACCOUNT.dbo.KitoFilterRunbookProbe
 UNION ALL
 SELECT N'SRO_VT_SHARD',ProbeId,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(varbinary(max),Payload)),2),
        CASE WHEN CONVERT(nvarchar(32),DATABASEPROPERTYEX(N'SRO_VT_SHARD','Updateability'))=N'READ_ONLY' THEN 1 ELSE 0 END FROM SRO_VT_SHARD.dbo.KitoFilterRunbookProbe
 UNION ALL
 SELECT N'KitoFilter_Test',ProbeId,CONVERT(varchar(64),HASHBYTES('SHA2_256',CONVERT(varbinary(max),Payload)),2),
        CASE WHEN CONVERT(nvarchar(32),DATABASEPROPERTYEX(N'KitoFilter_Test','Updateability'))=N'READ_ONLY' THEN 1 ELSE 0 END FROM dbo.KitoFilterRunbookKeep
) AS probes ORDER BY DatabaseName;
