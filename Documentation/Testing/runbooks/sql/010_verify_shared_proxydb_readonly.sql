-- RC-1 CURRENT read-only metadata/count check; not recovery/data/permission acceptance.
-- sqlcmd -N -b -S <trusted authorized staging> -E -d DuckSoup_RC1_Staging
--   -v ProxyDb="DuckSoup_RC1_Staging" ExpectedProductCount="4" -i this-file.sql
-- Expected4 after forward/replay;3 after inclusive rollback4;0 after full product rollback1.
SET NOCOUNT ON;
DECLARE @ProxyDb sysname=N'$(ProxyDb)', @Expected int=TRY_CONVERT(int,N'$(ExpectedProductCount)');
IF DB_NAME()<>@ProxyDb OR @ProxyDb NOT LIKE N'DuckSoup[_]RC1[_]%' OR @Expected NOT IN(0,3,4) OR @Expected IS NULL
    THROW 51430,'Wrong isolated ProxyDb/expected phase; never use original/game DBs.',1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory',N'U') IS NULL THROW 51431,'Missing real source legacy EF history.',1;
IF (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId IN(N'20230113152954_initial',N'20230113154739_2023_01_13_1',N'20230130080820_2023_01_30_1',N'20230802152022_2023_08_02_1'))<>4
    THROW 51432,'Missing checked-out legacy migration prerequisites.',1;
IF OBJECT_ID(N'dbo.Event',N'U') IS NULL OR OBJECT_ID(N'dbo.GlobalSetting',N'U') IS NULL OR OBJECT_ID(N'dbo.Machine',N'U') IS NULL OR OBJECT_ID(N'dbo.Service',N'U') IS NULL OR OBJECT_ID(N'dbo.User',N'U') IS NULL
    THROW 51433,'Legacy table missing; product rollback must preserve it.',1;
DECLARE @Count int=0;
IF OBJECT_ID(N'platform.__SchemaMigration',N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT @Count=COUNT(*) FROM platform.__SchemaMigration;',N'@Count int OUTPUT',@Count OUTPUT;
IF @Count<>@Expected THROW 51434,'Unexpected product journal count.',1;
IF @Expected=4
BEGIN
    IF OBJECT_ID(N'platform.HostDatabaseContract',N'U') IS NULL OR OBJECT_ID(N'platform.DuckSoupInstallationBinding',N'U') IS NULL THROW 51435,'0004 product objects missing.',1;
    IF NOT EXISTS(SELECT 1 FROM platform.HostDatabaseContract WHERE ContractKey='ducksoup-proxy-v1' AND ContractVersion=1 AND DatabaseName=DB_NAME() AND HostApiVersion='2.2.0-RELEASE')
        THROW 51436,'Host marker mismatch; no automatic rebind.',1;
    IF EXISTS(SELECT 1 FROM control.Installation i LEFT JOIN platform.DuckSoupInstallationBinding b ON b.CustomerId=i.CustomerId AND b.InstallationId=i.InstallationId WHERE b.InstallationId IS NULL)
        THROW 51437,'Tenant installation binding/backfill missing.',1;
END;
IF @Expected IN(0,3) AND (OBJECT_ID(N'platform.HostDatabaseContract',N'U') IS NOT NULL OR OBJECT_ID(N'platform.DuckSoupInstallationBinding',N'U') IS NOT NULL)
    THROW 51438,'Inclusive rollback4 left 0004 objects.',1;
SELECT DB_NAME() AS ProxyDb, @Count AS ProductJournalCount, (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) AS LegacyHistoryRows,
 (SELECT COUNT(*) FROM dbo.Event) AS LegacyEventRows, (SELECT COUNT(*) FROM dbo.GlobalSetting) AS LegacySettingRows,
 (SELECT COUNT(*) FROM dbo.Machine) AS LegacyMachineRows, (SELECT COUNT(*) FROM dbo.Service) AS LegacyServiceRows,
 (SELECT COUNT(*) FROM dbo.[User]) AS LegacyUserRows;
GO
