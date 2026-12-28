-- Requires the real platform/installation/filter_db_permissions.sql to have run.
-- Effective SQL role tests on temporary WITHOUT LOGIN users. All fixture mutations
-- (including unexpectedly permitted writes) roll back. No server login/password.
SET NOCOUNT ON;
SET XACT_ABORT OFF;
IF DB_NAME()<>N'KitoFilter_Test' OR COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51160, 'Wrong test DB/instance.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'KitoFilter.Runbook' AND CONVERT(nvarchar(128),value)=N'2026-12-28-isolated-fixture')
    THROW 51161, 'Isolated fixture marker required.', 1;
IF DATABASE_PRINCIPAL_ID(N'KitoFilterCmp') IS NULL OR DATABASE_PRINCIPAL_ID(N'KitoFilterCap') IS NULL
    THROW 51162, 'Real CMP/CAP SQL roles missing.', 1;
IF DATABASE_PRINCIPAL_ID(N'KF_RunbookCmpProbe') IS NOT NULL OR DATABASE_PRINCIPAL_ID(N'KF_RunbookCapProbe') IS NOT NULL
    THROW 51163, 'Probe name conflict; refusing existing principals.', 1;
BEGIN TRANSACTION;
BEGIN TRY
    CREATE USER KF_RunbookCmpProbe WITHOUT LOGIN;
    CREATE USER KF_RunbookCapProbe WITHOUT LOGIN;
    ALTER ROLE KitoFilterCmp ADD MEMBER KF_RunbookCmpProbe;
    ALTER ROLE KitoFilterCap ADD MEMBER KF_RunbookCapProbe;
    EXECUTE AS USER=N'KF_RunbookCmpProbe';
    IF ISNULL(HAS_PERMS_BY_NAME(N'control.Session','OBJECT','SELECT'),0)<>1
     OR ISNULL(HAS_PERMS_BY_NAME(N'filter.SettingValue','OBJECT','UPDATE'),0)<>1
     OR ISNULL(HAS_PERMS_BY_NAME(N'filter.Customer','OBJECT','INSERT'),0)<>0
     OR ISNULL(HAS_PERMS_BY_NAME(N'filter.LicenseRef','OBJECT','UPDATE'),0)<>0
     OR ISNULL(HAS_PERMS_BY_NAME(N'control.OperatorGrant','OBJECT','UPDATE'),0)<>0
     OR ISNULL(HAS_PERMS_BY_NAME(N'control.Audit','OBJECT','DELETE'),0)<>0
        THROW 51164, 'CMP permission matrix failed.', 1;
    BEGIN TRY
        INSERT filter.Customer(DisplayName) VALUES(N'UNEXPECTED-CMP-WRITE');
        THROW 51165, 'CMP owner mutation unexpectedly allowed.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER()<>229 THROW;
        PRINT 'PASS: actual CMP customer INSERT denied (SQL229).';
    END CATCH;
    REVERT;
    EXECUTE AS USER=N'KF_RunbookCapProbe';
    IF ISNULL(HAS_PERMS_BY_NAME(N'filter.Customer','OBJECT','INSERT'),0)<>1
     OR ISNULL(HAS_PERMS_BY_NAME(N'control.Session','OBJECT','SELECT'),0)<>1
     OR ISNULL(HAS_PERMS_BY_NAME(N'filter.SettingValue','OBJECT','UPDATE'),0)<>0
     OR ISNULL(HAS_PERMS_BY_NAME(N'filter.ActionRequest','OBJECT','INSERT'),0)<>0
     OR ISNULL(HAS_PERMS_BY_NAME(N'control.Operator','OBJECT','UPDATE'),0)<>0
     OR ISNULL(HAS_PERMS_BY_NAME(N'control.Audit','OBJECT','DELETE'),0)<>0
        THROW 51166, 'CAP permission matrix failed.', 1;
    BEGIN TRY
        DELETE control.Audit;
        THROW 51167, 'CAP audit deletion unexpectedly allowed.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER()<>229 THROW;
        PRINT 'PASS: actual CAP audit DELETE denied (SQL229).';
    END CATCH;
    REVERT;
    ROLLBACK;
    PRINT 'PASS: effective SQL role matrix checked, all temporary users/writes rolled back.';
END TRY
BEGIN CATCH
    IF USER_NAME() IN(N'KF_RunbookCmpProbe',N'KF_RunbookCapProbe') REVERT;
    IF XACT_STATE()<>0 ROLLBACK;
    THROW;
END CATCH;
