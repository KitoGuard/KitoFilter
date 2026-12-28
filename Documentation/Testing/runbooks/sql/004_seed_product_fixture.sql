-- Test data ONLY in the freshly created isolated product DB. No live player data,
-- no real password/session/license secret, no runtime acknowledgment or game mutation.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF DB_NAME()<>N'KitoFilter_Test' OR COALESCE(CONVERT(nvarchar(128),SERVERPROPERTY('InstanceName')),N'')<>N'KITOFILTER_STAGING'
    THROW 51140, 'Wrong test DB/instance.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.extended_properties WHERE class=0 AND name=N'KitoFilter.Runbook' AND CONVERT(nvarchar(128),value)=N'2026-12-28-isolated-fixture')
    THROW 51141, 'Isolated fixture marker required.', 1;
IF EXISTS(SELECT 1 FROM filter.FeatureDefinition WHERE FeatureId=N'AUTO-011')
 OR EXISTS(SELECT 1 FROM filter.Customer WHERE DisplayName=N'KF-RUNBOOK-CUSTOMER')
    THROW 51142, 'Fixture already exists; refusing overwrite.', 1;
BEGIN TRANSACTION;
INSERT filter.FeatureDefinition(FeatureId,Name,Domain,IsEnabled,ActivationMode) VALUES(N'AUTO-011',N'Runbook fixture; NOT running','AUTO',0,11);
INSERT filter.SettingDefinition(FeatureId,SettingKey,ValueType,DefaultValue,ActivationMode,OwnerComponent)
VALUES(N'AUTO-011',N'RunbookText','string',N'fixture-default',0,0);
DECLARE @setting int=CONVERT(int,SCOPE_IDENTITY());
INSERT filter.SettingValue(SettingId,ScopeType,ScopeId,SavedValue,EffectiveValue,PendingActivation,SavedRevision,EffectiveRevision,HasRuntimeAcknowledgement)
VALUES(@setting,'Server',N'00000000000000000000000000000001',N'fixture-saved',NULL,0,7,0,0);
INSERT filter.Customer(DisplayName,Status) VALUES(N'KF-RUNBOOK-CUSTOMER','Active');
DECLARE @customer int=CONVERT(int,SCOPE_IDENTITY());
INSERT control.Installation(InstallationId,CustomerId,DisplayName,Status)
VALUES('00000000-0000-0000-0000-000000000001',@customer,N'Runbook disabled installation','Disabled');
INSERT control.Audit(AuditId,PrincipalId,Audience,CustomerId,InstallationId,Action,Outcome,OperationId,AtUtc)
VALUES(NEWID(),NULL,'Customer',@customer,'00000000-0000-0000-0000-000000000001',N'runbook-fixture',N'NOT runtime applied',NULL,SYSUTCDATETIME());
COMMIT;
PRINT 'SEEDED: product test setting/customer/control records; no game/runtime apply claimed.';
