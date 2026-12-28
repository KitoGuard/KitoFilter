-- Run AFTER seeding, after rollback3 (v2), rollback2 (v1), and after reapply.
-- Fixed reviewed dynamic SQL avoids absent-table compile issues. No secret data.
SET NOCOUNT ON;
IF DB_NAME()<>N'KitoFilter_Test' OR COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51150, 'Wrong test DB/instance.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'KitoFilter.Runbook' AND CONVERT(nvarchar(128),value)=N'2026-12-28-isolated-fixture')
    THROW 51151, 'Isolated fixture marker required.', 1;
IF OBJECT_ID(N'filter.SettingValue',N'U') IS NULL THROW 51152, 'Run this check only while 0001 remains applied.', 1;
EXEC(N'IF (SELECT COUNT(*) FROM filter.Customer WHERE DisplayName=N''KF-RUNBOOK-CUSTOMER'')<>1 THROW 51153,''Customer fixture not preserved.'',1;
IF (SELECT COUNT(*) FROM filter.SettingValue v JOIN filter.SettingDefinition d ON d.SettingId=v.SettingId
 WHERE d.FeatureId=N''AUTO-011'' AND d.SettingKey=N''RunbookText'' AND v.SavedValue=N''fixture-saved'' AND v.EffectiveValue IS NULL)<>1
 THROW 51154,''Saved/unacknowledged setting fixture not preserved.'',1;');
IF COL_LENGTH(N'filter.SettingValue',N'HasRuntimeAcknowledgement') IS NOT NULL
    EXEC(N'IF EXISTS(SELECT 1 FROM filter.SettingValue WHERE HasRuntimeAcknowledgement<>0) THROW 51155,''Fixture incorrectly claims runtime acknowledgment.'',1;');
PRINT 'PASS: original 0001 product fixture retained; runtime acknowledgment remains absent.';
