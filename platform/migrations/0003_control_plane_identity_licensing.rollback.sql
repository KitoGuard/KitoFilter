-- Rollback only product control-plane tables; stop both control hosts first and back up operator/audit data.
-- Original customer/game DBs and 0001 settings/action/customer/license rows are preserved.
IF OBJECT_ID(N'control.Audit', N'U') IS NOT NULL DROP TABLE control.Audit;
IF OBJECT_ID(N'control.Operation', N'U') IS NOT NULL DROP TABLE control.Operation;
IF OBJECT_ID(N'control.LicenseEntitlement', N'U') IS NOT NULL DROP TABLE control.LicenseEntitlement;
IF OBJECT_ID(N'control.LicenseBinding', N'U') IS NOT NULL DROP TABLE control.LicenseBinding;
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name=N'UQ_ControlLicenseRef_Tenant') ALTER TABLE filter.LicenseRef DROP CONSTRAINT UQ_ControlLicenseRef_Tenant;
IF OBJECT_ID(N'control.Session', N'U') IS NOT NULL DROP TABLE control.Session;
IF OBJECT_ID(N'control.OperatorGrant', N'U') IS NOT NULL DROP TABLE control.OperatorGrant;
IF OBJECT_ID(N'control.Operator', N'U') IS NOT NULL DROP TABLE control.Operator;
IF OBJECT_ID(N'control.Installation', N'U') IS NOT NULL DROP TABLE control.Installation;
IF EXISTS (SELECT 1 FROM sys.schemas WHERE name=N'control') DROP SCHEMA control;
