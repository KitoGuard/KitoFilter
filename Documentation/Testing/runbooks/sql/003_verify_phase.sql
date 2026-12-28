-- sqlcmd variables: Phase must be baseline, full, v2, v1, empty or atomic.
-- All checks are read-only. Compile-time references to removed objects/columns
-- are avoided with fixed, reviewed dynamic batches (not a client SQL channel).
SET NOCOUNT ON;
IF DB_NAME()<>N'KitoFilter_Test' OR COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51120, 'Wrong test DB/instance.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'KitoFilter.Runbook' AND CONVERT(nvarchar(128),value)=N'2026-12-28-isolated-fixture')
    THROW 51121, 'Isolated fixture marker required.', 1;
DECLARE @phase varchar(16)='$(Phase)',@expected int;
IF @phase NOT IN('baseline','full','v2','v1','empty','atomic') THROW 51122, 'Unknown verification phase.', 1;
SET @expected=CASE @phase WHEN 'full' THEN 3 WHEN 'atomic' THEN 3 WHEN 'v2' THEN 2 WHEN 'v1' THEN 1 ELSE 0 END;
IF @phase='baseline'
BEGIN
    IF OBJECT_ID(N'platform.__SchemaMigration',N'U') IS NOT NULL THROW 51123, 'Read-only plan unexpectedly created a journal.', 1;
END
ELSE
BEGIN
    IF OBJECT_ID(N'platform.__SchemaMigration',N'U') IS NULL THROW 51124, 'Journal must remain after rollback.', 1;
    DECLARE @actual int;
    EXEC sys.sp_executesql N'SELECT @actual=COUNT(*) FROM platform.__SchemaMigration;',N'@actual int OUTPUT',@actual OUTPUT;
    IF @actual<>@expected THROW 51125, 'Unexpected applied migration count.', 1;
    EXEC sys.sp_executesql N'IF EXISTS(SELECT 1 FROM platform.__SchemaMigration WHERE MigrationId<1 OR MigrationId>@expected) THROW 51126,''Unexpected journal migration ID.'',1;',N'@expected int',@expected;
END;
IF (SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID(N'filter'))<>CASE WHEN @expected=0 THEN 0 ELSE 9 END
    THROW 51127, 'Unexpected filter table count (including failed atomicity probe).', 1;
IF (SELECT COUNT(*) FROM sys.tables WHERE schema_id=SCHEMA_ID(N'control'))<>CASE WHEN @expected=3 THEN 8 ELSE 0 END
    THROW 51128, 'Unexpected control table count.', 1;
IF @expected>0 AND EXISTS(SELECT 1 FROM sys.tables WHERE schema_id=SCHEMA_ID(N'filter')
 AND name NOT IN(N'FeatureDefinition',N'FeatureRuntimeState',N'SettingDefinition',N'SettingValue',N'AuditRecord',N'ActionRequest',N'PluginMetadata',N'Customer',N'LicenseRef'))
    THROW 51129, 'Unexpected filter table.', 1;
IF @expected=3 AND EXISTS(SELECT 1 FROM sys.tables WHERE schema_id=SCHEMA_ID(N'control')
 AND name NOT IN(N'Installation',N'Operator',N'OperatorGrant',N'Session',N'LicenseBinding',N'LicenseEntitlement',N'Operation',N'Audit'))
    THROW 51130, 'Unexpected control table.', 1;
IF @expected>=2
BEGIN
    IF COL_LENGTH(N'filter.SettingValue',N'SavedRevision') IS NULL
     OR COL_LENGTH(N'filter.SettingValue',N'EffectiveRevision') IS NULL
     OR COL_LENGTH(N'filter.SettingValue',N'HasRuntimeAcknowledgement') IS NULL
        THROW 51131, '0002 acknowledgment columns missing.', 1;
END
ELSE IF COL_LENGTH(N'filter.SettingValue',N'SavedRevision') IS NOT NULL
 OR COL_LENGTH(N'filter.SettingValue',N'EffectiveRevision') IS NOT NULL
 OR COL_LENGTH(N'filter.SettingValue',N'HasRuntimeAcknowledgement') IS NOT NULL
    THROW 51132, '0002 columns must be absent at this phase.', 1;
IF @expected=3
BEGIN
    IF COL_LENGTH(N'control.Session',N'ElevatedUntilUtc') IS NULL OR COL_LENGTH(N'control.LicenseBinding',N'CustomerId') IS NULL
        THROW 51133, '0003 step-up/tenant columns missing.', 1;
    IF NOT EXISTS(SELECT 1 FROM sys.key_constraints WHERE name=N'UQ_ControlLicenseRef_Tenant')
     OR NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_ControlLicense_Tenant')
     OR NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_ControlLicense_Installation')
        THROW 51134, '0003 tenant-qualified constraints missing.', 1;
END
ELSE IF EXISTS(SELECT 1 FROM sys.key_constraints WHERE name=N'UQ_ControlLicenseRef_Tenant')
    THROW 51135, '0003 candidate key survived rollback.', 1;
IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1)
 OR EXISTS(SELECT 1 FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1)
    THROW 51136, 'Disabled/untrusted constraints found.', 1;
IF OBJECT_ID(N'filter.KfAtomicityProbe',N'U') IS NOT NULL THROW 51137, 'Failed migration left its probe table behind.', 1;
IF (SELECT COUNT(*) FROM dbo.KitoFilterRunbookKeep WHERE ProbeId=1 AND Payload=N'keep-through-product-rollback')<>1
    THROW 51138, 'Unrelated product-DB data was not preserved.', 1;
SELECT @phase AS VerifiedPhase,@expected AS AppliedMigrations;
SELECT SCHEMA_NAME(schema_id) AS SchemaName,name AS TableName FROM sys.tables ORDER BY SchemaName,TableName;
SELECT name,is_disabled,is_not_trusted FROM sys.foreign_keys ORDER BY name;
IF OBJECT_ID(N'platform.__SchemaMigration',N'U') IS NOT NULL
    EXEC(N'SELECT MigrationId,Name,ChecksumSha FROM platform.__SchemaMigration ORDER BY MigrationId;');
PRINT 'PASS: phase/schema/journal/constraints/unrelated data verified; NOT live game runtime acceptance.';
