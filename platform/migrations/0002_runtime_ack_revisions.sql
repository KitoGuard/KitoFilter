-- 0002_runtime_ack_revisions.sql
-- Additive saved/effective revision evidence. Does not modify 0001 or original game DBs.
-- Old rows have no runtime acknowledgment; equality of two old values is not proof of apply.
IF COL_LENGTH(N'filter.SettingValue', N'SavedRevision') IS NULL
    ALTER TABLE filter.SettingValue ADD SavedRevision bigint NOT NULL CONSTRAINT DF_SettingValue_SavedRevision DEFAULT (0);
IF COL_LENGTH(N'filter.SettingValue', N'EffectiveRevision') IS NULL
    ALTER TABLE filter.SettingValue ADD EffectiveRevision bigint NOT NULL CONSTRAINT DF_SettingValue_EffectiveRevision DEFAULT (0);
IF COL_LENGTH(N'filter.SettingValue', N'HasRuntimeAcknowledgement') IS NULL
    ALTER TABLE filter.SettingValue ADD HasRuntimeAcknowledgement bit NOT NULL CONSTRAINT DF_SettingValue_HasAck DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SettingValue_Revisions')
    ALTER TABLE filter.SettingValue ADD CONSTRAINT CK_SettingValue_Revisions CHECK
        (SavedRevision >= 0 AND EffectiveRevision >= 0 AND EffectiveRevision <= SavedRevision);
GO
