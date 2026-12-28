-- Rollback only new metadata; preserve all existing saved/effective setting values.
-- Older consumers cannot infer truthful runtime acknowledgment; downgrade requires operator review.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SettingValue_Revisions')
    ALTER TABLE filter.SettingValue DROP CONSTRAINT CK_SettingValue_Revisions;
IF COL_LENGTH(N'filter.SettingValue', N'HasRuntimeAcknowledgement') IS NOT NULL
BEGIN
    ALTER TABLE filter.SettingValue DROP CONSTRAINT DF_SettingValue_HasAck;
    ALTER TABLE filter.SettingValue DROP COLUMN HasRuntimeAcknowledgement;
END;
IF COL_LENGTH(N'filter.SettingValue', N'EffectiveRevision') IS NOT NULL
BEGIN
    ALTER TABLE filter.SettingValue DROP CONSTRAINT DF_SettingValue_EffectiveRevision;
    ALTER TABLE filter.SettingValue DROP COLUMN EffectiveRevision;
END;
IF COL_LENGTH(N'filter.SettingValue', N'SavedRevision') IS NOT NULL
BEGIN
    ALTER TABLE filter.SettingValue DROP CONSTRAINT DF_SettingValue_SavedRevision;
    ALTER TABLE filter.SettingValue DROP COLUMN SavedRevision;
END;
