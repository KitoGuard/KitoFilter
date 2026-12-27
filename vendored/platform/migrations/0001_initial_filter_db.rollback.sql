-- 0001_initial_filter_db.rollback.sql
-- Best-effort rollback of migration 0001. Affects ONLY the product-owned Filter DB objects
-- created by 0001 (platform + filter schemas). NEVER touches original game databases.
-- Must be tested against a staging SQL Server before production use (AGENT.md §14).

IF OBJECT_ID(N'filter.LicenseRef', N'U') IS NOT NULL DROP TABLE filter.LicenseRef;
IF OBJECT_ID(N'filter.Customer', N'U') IS NOT NULL DROP TABLE filter.Customer;
IF OBJECT_ID(N'filter.PluginMetadata', N'U') IS NOT NULL DROP TABLE filter.PluginMetadata;
IF OBJECT_ID(N'filter.ActionRequest', N'U') IS NOT NULL DROP TABLE filter.ActionRequest;
IF OBJECT_ID(N'filter.SettingValue', N'U') IS NOT NULL DROP TABLE filter.SettingValue;
IF OBJECT_ID(N'filter.SettingDefinition', N'U') IS NOT NULL DROP TABLE filter.SettingDefinition;
IF OBJECT_ID(N'filter.FeatureRuntimeState', N'U') IS NOT NULL DROP TABLE filter.FeatureRuntimeState;
IF OBJECT_ID(N'filter.FeatureDefinition', N'U') IS NOT NULL DROP TABLE filter.FeatureDefinition;
IF OBJECT_ID(N'platform.__SchemaMigration', N'U') IS NOT NULL DROP TABLE platform.__SchemaMigration;
IF EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'filter') DROP SCHEMA filter;
IF EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'platform') DROP SCHEMA platform;
