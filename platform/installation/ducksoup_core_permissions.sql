-- Optional operator-applied LEGACY CORE runtime role for the shared ProxyDb.
-- Requires host EF schema already applied by a separate privileged isolated operator.
-- Does NOT grant DDL, product control privileges, or any original-game DB permission.
IF DB_NAME() LIKE N'SRO[_]VT[_]%' OR DB_NAME() IN(N'master',N'model',N'msdb',N'tempdb') THROW 51410,'Use DuckSoup ProxyDb.',1;
IF NOT EXISTS(SELECT 1 FROM sys.database_principals WHERE name=N'KitoFilterDuckSoupCore') CREATE ROLE KitoFilterDuckSoupCore;
GRANT SELECT ON dbo.Event TO KitoFilterDuckSoupCore;
GRANT SELECT,INSERT,UPDATE ON dbo.GlobalSetting TO KitoFilterDuckSoupCore;
GRANT SELECT ON dbo.Machine TO KitoFilterDuckSoupCore;
GRANT SELECT ON dbo.Service TO KitoFilterDuckSoupCore;
GRANT SELECT,INSERT,UPDATE,DELETE ON dbo.[User] TO KitoFilterDuckSoupCore;
GRANT SELECT ON dbo.__EFMigrationsHistory TO KitoFilterDuckSoupCore;
-- Legacy UserService needs its own user hash columns; this identity is NEVER CMP/CAP.
-- Source reviewed, NOT SQL executed. Review all actual legacy core callsites before deployment.
