-- RUNBOOK FIXTURES ONLY, NOT a vSRO schema or a production installer.
-- Run as an authorized staging administrator in master on a NEW SQL Server
-- 2022 Developer named instance KITOFILTER_STAGING. Refuses every existing DB.
-- No credentials, restores, DROP DATABASE, forced disconnect or game-table DML.
SET NOCOUNT ON;
IF DB_NAME()<>N'master' THROW 51100, 'Run staging database creation in master.', 1;
IF COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51101, 'This runbook requires the isolated KITOFILTER_STAGING named instance.', 1;
IF CONVERT(nvarchar(128),SERVERPROPERTY('Edition')) NOT LIKE N'%Developer%'
    OR CONVERT(int,SERVERPROPERTY('ProductMajorVersion'))<16
    THROW 51102, 'Use SQL Server 2022+ Developer staging, never a production instance.', 1;
IF EXISTS(SELECT 1 FROM sys.servers WHERE is_linked=1) OR EXISTS(SELECT 1 FROM sys.databases WHERE database_id>4)
    THROW 51104, 'Require a fresh isolated instance: no linked server or pre-existing user DB.', 1;
IF DB_ID(N'SRO_VT_ACCOUNT') IS NOT NULL OR DB_ID(N'SRO_VT_SHARD') IS NOT NULL OR DB_ID(N'KitoFilter_Test') IS NOT NULL
    THROW 51103, 'Test databases already exist. Refusing reuse, overwrite or automatic deletion.', 1;
CREATE DATABASE SRO_VT_ACCOUNT;
GO
CREATE DATABASE SRO_VT_SHARD;
GO
CREATE DATABASE KitoFilter_Test;
GO
USE SRO_VT_ACCOUNT;
EXEC sys.sp_addextendedproperty @name=N'KitoFilter.Runbook',@value=N'2026-12-28-isolated-fixture';
CREATE TABLE dbo.KitoFilterRunbookProbe(ProbeId int NOT NULL PRIMARY KEY, Payload nvarchar(64) NOT NULL);
INSERT dbo.KitoFilterRunbookProbe VALUES(1,N'account-isolation-baseline');
GO
USE SRO_VT_SHARD;
EXEC sys.sp_addextendedproperty @name=N'KitoFilter.Runbook',@value=N'2026-12-28-isolated-fixture';
CREATE TABLE dbo.KitoFilterRunbookProbe(ProbeId int NOT NULL PRIMARY KEY, Payload nvarchar(64) NOT NULL);
INSERT dbo.KitoFilterRunbookProbe VALUES(1,N'shard-isolation-baseline');
GO
USE KitoFilter_Test;
EXEC sys.sp_addextendedproperty @name=N'KitoFilter.Runbook',@value=N'2026-12-28-isolated-fixture';
-- An unrelated product-DB row must survive every product-schema rollback.
CREATE TABLE dbo.KitoFilterRunbookKeep(ProbeId int NOT NULL PRIMARY KEY, Payload nvarchar(64) NOT NULL);
INSERT dbo.KitoFilterRunbookKeep VALUES(1,N'keep-through-product-rollback');
GO
USE master;
ALTER DATABASE SRO_VT_ACCOUNT SET READ_ONLY;
ALTER DATABASE SRO_VT_SHARD SET READ_ONLY;
SELECT name,state_desc,is_read_only FROM sys.databases
WHERE name IN(N'SRO_VT_ACCOUNT',N'SRO_VT_SHARD',N'KitoFilter_Test') ORDER BY name;
PRINT 'CREATED: isolated test fixtures only; NOT original vSRO schemas/client acceptance.';
