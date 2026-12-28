-- ORIGINAL-SCHEMA PROFILE ONLY. Run AFTER authorized sanitized ACCOUNT/SHARD
-- backups were restored to a NEW isolated Developer instance and made read-only.
-- Creates a fresh product DB only; NEVER creates fixture tables in the game DBs.
SET NOCOUNT ON;
IF DB_NAME()<>N'master' THROW 51170, 'Run product-DB creation in master.', 1;
IF COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51171, 'Wrong isolated named instance.', 1;
IF CONVERT(nvarchar(128),SERVERPROPERTY('Edition')) NOT LIKE N'%Developer%'
 OR CONVERT(int,SERVERPROPERTY('ProductMajorVersion'))<16
    THROW 51172, 'SQL Server 2022+ Developer staging required.', 1;
IF EXISTS(SELECT 1 FROM sys.servers WHERE is_linked=1)
 OR EXISTS(SELECT 1 FROM sys.databases WHERE database_id>4 AND name NOT IN(N'SRO_VT_ACCOUNT',N'SRO_VT_SHARD'))
    THROW 51176, 'Only the two authorized game-schema copies may pre-exist; no linked servers.', 1;
IF DB_ID(N'SRO_VT_ACCOUNT') IS NULL OR DB_ID(N'SRO_VT_SHARD') IS NULL
    THROW 51173, 'Restore both authorized game-schema copies first.', 1;
IF (SELECT COUNT(*) FROM sys.databases WHERE name IN(N'SRO_VT_ACCOUNT',N'SRO_VT_SHARD') AND state=0 AND is_read_only=1)<>2
    THROW 51174, 'Both restored game DBs must be online and read-only.', 1;
IF DB_ID(N'KitoFilter_Test') IS NOT NULL THROW 51175, 'Product test DB already exists; refusing overwrite.', 1;
CREATE DATABASE KitoFilter_Test;
GO
USE KitoFilter_Test;
EXEC sys.sp_addextendedproperty @name=N'KitoFilter.Runbook',@value=N'2026-12-28-isolated-fixture';
CREATE TABLE dbo.KitoFilterRunbookKeep(ProbeId int NOT NULL PRIMARY KEY, Payload nvarchar(64) NOT NULL);
INSERT dbo.KitoFilterRunbookKeep VALUES(1,N'keep-through-product-rollback');
PRINT 'CREATED: isolated product test DB only; restored game schemas/data untouched.';
