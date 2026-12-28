-- Reverse only product-owned 0004 bindings/marker. Stop product hosts and back up first.
-- Leaves every dbo DuckSoup table, __EFMigrationsHistory, setting/user record, game DB,
-- and 0001..0003 product record unchanged. Framework journal removal is runner-owned.
IF OBJECT_ID(N'platform.DuckSoupInstallationBinding',N'U') IS NOT NULL DROP TABLE platform.DuckSoupInstallationBinding;
IF OBJECT_ID(N'platform.HostDatabaseContract',N'U') IS NOT NULL DROP TABLE platform.HostDatabaseContract;
