-- Operator-applied permissions for an isolated SHARED DuckSoup ProxyDb after product0001..0004.
-- No login/password is created. Bind your own restricted SQL users to these roles separately.
-- Never run against SRO_VT_* or a system DB. Migration/operator tooling uses a separate privileged principal.
IF DB_NAME() LIKE N'SRO[_]VT[_]%' OR DB_NAME() IN (N'master',N'model',N'msdb',N'tempdb')
    THROW 51020, 'Use DuckSoup ProxyDb, separate from original game/system databases.', 1;
IF NOT EXISTS(SELECT 1 FROM sys.database_principals WHERE name=N'KitoFilterCmp') CREATE ROLE KitoFilterCmp;
IF NOT EXISTS(SELECT 1 FROM sys.database_principals WHERE name=N'KitoFilterCap') CREATE ROLE KitoFilterCap;
GO
GRANT SELECT ON control.Operator TO KitoFilterCmp;
GRANT SELECT ON control.OperatorGrant TO KitoFilterCmp;
GRANT SELECT, INSERT, UPDATE ON control.Session TO KitoFilterCmp;
GRANT SELECT, INSERT, UPDATE ON control.Operation TO KitoFilterCmp;
GRANT SELECT, INSERT ON control.Audit TO KitoFilterCmp;
GRANT SELECT ON control.Installation TO KitoFilterCmp;
GRANT SELECT ON filter.Customer TO KitoFilterCmp;
GRANT SELECT ON filter.LicenseRef TO KitoFilterCmp;
GRANT SELECT ON control.LicenseBinding TO KitoFilterCmp;
GRANT SELECT ON control.LicenseEntitlement TO KitoFilterCmp;
GRANT SELECT, INSERT ON filter.FeatureDefinition TO KitoFilterCmp;
GRANT SELECT, INSERT ON filter.SettingDefinition TO KitoFilterCmp;
GRANT SELECT, INSERT, UPDATE ON filter.SettingValue TO KitoFilterCmp;
GRANT SELECT, INSERT, UPDATE ON filter.ActionRequest TO KitoFilterCmp;
GRANT SELECT ON platform.__SchemaMigration TO KitoFilterCmp;
-- Deny product-owner mutations even if a CMP user is later placed in a broad application role.
DENY INSERT, UPDATE, DELETE ON filter.Customer TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON filter.LicenseRef TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON control.Installation TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON control.LicenseBinding TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON control.LicenseEntitlement TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON control.Operator TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON control.OperatorGrant TO KitoFilterCmp;
DENY DELETE ON control.Audit TO KitoFilterCmp;
GO
GRANT SELECT ON control.Operator TO KitoFilterCap;
GRANT SELECT ON control.OperatorGrant TO KitoFilterCap;
GRANT SELECT, INSERT, UPDATE ON control.Session TO KitoFilterCap;
GRANT SELECT, INSERT, UPDATE ON control.Operation TO KitoFilterCap;
GRANT SELECT, INSERT ON control.Audit TO KitoFilterCap;
GRANT SELECT, INSERT, UPDATE ON filter.Customer TO KitoFilterCap;
GRANT SELECT, INSERT, UPDATE ON control.Installation TO KitoFilterCap;
GRANT SELECT, INSERT, UPDATE ON filter.LicenseRef TO KitoFilterCap;
GRANT SELECT, INSERT, UPDATE ON control.LicenseBinding TO KitoFilterCap;
GRANT SELECT, INSERT ON control.LicenseEntitlement TO KitoFilterCap;
GRANT SELECT ON platform.__SchemaMigration TO KitoFilterCap;
DENY INSERT, UPDATE, DELETE ON control.Operator TO KitoFilterCap;
DENY INSERT, UPDATE, DELETE ON control.OperatorGrant TO KitoFilterCap;
DENY INSERT, UPDATE, DELETE ON filter.SettingValue TO KitoFilterCap;
DENY INSERT, UPDATE, DELETE ON filter.ActionRequest TO KitoFilterCap;
DENY DELETE ON control.Audit TO KitoFilterCap;
GO
-- Neither SQL user receives any permission in customer game DBs. Do not grant db_owner to these app users.
-- These roles do NOT replace application session/RBAC/tenant checks or isolated-DB negative tests.

-- Shared DuckSoup ProxyDb contract (0004): product runtime can inspect legacy metadata/history,
-- NEVER legacy passwords, legacy global settings writes, or original game databases.
GRANT SELECT ON dbo.__EFMigrationsHistory TO KitoFilterCmp;
GRANT SELECT ON dbo.__EFMigrationsHistory TO KitoFilterCap;
GRANT VIEW DEFINITION ON dbo.[Event] TO KitoFilterCmp;
GRANT VIEW DEFINITION ON dbo.[GlobalSetting] TO KitoFilterCmp;
GRANT VIEW DEFINITION ON dbo.[Machine] TO KitoFilterCmp;
GRANT VIEW DEFINITION ON dbo.[Service] TO KitoFilterCmp;
GRANT VIEW DEFINITION ON dbo.[User] TO KitoFilterCmp;
GRANT SELECT ON platform.HostDatabaseContract TO KitoFilterCmp;
GRANT SELECT ON platform.DuckSoupInstallationBinding TO KitoFilterCmp;
GRANT VIEW DEFINITION ON dbo.[Event] TO KitoFilterCap;
GRANT VIEW DEFINITION ON dbo.[GlobalSetting] TO KitoFilterCap;
GRANT VIEW DEFINITION ON dbo.[Machine] TO KitoFilterCap;
GRANT VIEW DEFINITION ON dbo.[Service] TO KitoFilterCap;
GRANT VIEW DEFINITION ON dbo.[User] TO KitoFilterCap;
GRANT SELECT ON platform.HostDatabaseContract TO KitoFilterCap;
GRANT SELECT ON platform.DuckSoupInstallationBinding TO KitoFilterCap;
GRANT INSERT ON platform.DuckSoupInstallationBinding TO KitoFilterCap;
DENY INSERT, UPDATE, DELETE ON platform.HostDatabaseContract TO KitoFilterCmp;
DENY INSERT, UPDATE, DELETE ON platform.HostDatabaseContract TO KitoFilterCap;
DENY INSERT, UPDATE, DELETE ON platform.DuckSoupInstallationBinding TO KitoFilterCmp;
DENY UPDATE, DELETE ON platform.DuckSoupInstallationBinding TO KitoFilterCap;
GO
