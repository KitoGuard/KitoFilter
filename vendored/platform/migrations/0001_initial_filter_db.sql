-- 0001_initial_filter_db.sql
-- Product-owned Filter DB v1 (AGENT.md §3.2). ADDITIVE ONLY. Does not touch original game databases.
-- All objects live in dedicated schemas: platform (framework), filter (product data).
-- Honest status: compile-reviewed only; NOT yet executed against a live SQL Server (blocker B-2).
-- Rollback: 0001_initial_filter_db.rollback.sql (destructive to THIS schema only — never to game data).

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'platform')
    EXEC(N'CREATE SCHEMA platform;');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'filter')
    EXEC(N'CREATE SCHEMA filter;');
GO

-- Migration journal (checksum-verified, fail-closed)
IF OBJECT_ID(N'platform.__SchemaMigration', N'U') IS NULL
CREATE TABLE platform.__SchemaMigration
(
    MigrationId   int           NOT NULL PRIMARY KEY,
    Name          nvarchar(128) NOT NULL,
    ChecksumSha   char(64)      NOT NULL,
    AppliedAtUtc  datetime2(3)  NOT NULL CONSTRAINT DF_SchemaMigration_AppliedAt DEFAULT (SYSUTCDATETIME()),
    AppliedBy     nvarchar(128) NOT NULL CONSTRAINT DF_SchemaMigration_AppliedBy DEFAULT (SUSER_SNAME()),
    DurationMs    bigint        NOT NULL CONSTRAINT DF_SchemaMigration_Duration DEFAULT (0)
);
GO

-- Feature registry + truthful runtime state (AGENT.md §5/§10)
IF OBJECT_ID(N'filter.FeatureDefinition', N'U') IS NULL
CREATE TABLE filter.FeatureDefinition
(
    FeatureId      nvarchar(16)  NOT NULL PRIMARY KEY,          -- e.g. 'NET-001' (AGENT.md §15.13)
    Name           nvarchar(128) NOT NULL,
    Domain         varchar(16)   NOT NULL,
    Description    nvarchar(512) NULL,
    IsEnabled      bit           NOT NULL CONSTRAINT DF_FeatureDef_Enabled DEFAULT (0),
    ActivationMode tinyint       NOT NULL CONSTRAINT DF_FeatureDef_Activation DEFAULT (11), -- UNSUPPORTED until verified
    RegisteredAtUtc datetime2(3) NOT NULL CONSTRAINT DF_FeatureDef_Registered DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_FeatureDef_Domain CHECK (Domain IN ('SEC','NET','RULE','JOB','SOC','ITEM','EVT','PLAYER','CLIENT','ADMIN','AUTO','DATA','DIAG'))
);
GO

IF OBJECT_ID(N'filter.FeatureRuntimeState', N'U') IS NULL
CREATE TABLE filter.FeatureRuntimeState
(
    FeatureId     nvarchar(16)  NOT NULL PRIMARY KEY
        CONSTRAINT FK_FeatureRuntimeState_Feature FOREIGN KEY REFERENCES filter.FeatureDefinition (FeatureId),
    EffectiveState varchar(32)  NOT NULL,                      -- Running|Stopped|Pending|Blocked|Unknown
    AckSource     nvarchar(128) NULL,                          -- who acknowledged this state (component + instance)
    AppliedAtUtc  datetime2(3)  NOT NULL CONSTRAINT DF_FeatureRT_AppliedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_FeatureRT_State CHECK (EffectiveState IN ('Running','Stopped','Pending','Blocked','Unknown'))
);
GO

-- Settings with explicit activation modes (AGENT.md §10): saved vs effective vs pending
IF OBJECT_ID(N'filter.SettingDefinition', N'U') IS NULL
CREATE TABLE filter.SettingDefinition
(
    SettingId      int           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    FeatureId      nvarchar(16)  NOT NULL
        CONSTRAINT FK_SettingDef_Feature FOREIGN KEY REFERENCES filter.FeatureDefinition (FeatureId),
    SettingKey     nvarchar(128) NOT NULL,
    ValueType      varchar(16)   NOT NULL CONSTRAINT CK_SettingDef_ValueType CHECK (ValueType IN ('bool','int','string','json')),
    DefaultValue   nvarchar(max) NOT NULL,
    ActivationMode tinyint       NOT NULL CONSTRAINT CK_SettingDef_Activation CHECK (ActivationMode BETWEEN 0 AND 11),
    OwnerComponent tinyint       NOT NULL,
    Description    nvarchar(512) NULL,
    CONSTRAINT UQ_SettingDef_FeatureKey UNIQUE (FeatureId, SettingKey)
);
GO

IF OBJECT_ID(N'filter.SettingValue', N'U') IS NULL
CREATE TABLE filter.SettingValue
(
    SettingValueId    int           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    SettingId         int           NOT NULL
        CONSTRAINT FK_SettingValue_Definition FOREIGN KEY REFERENCES filter.SettingDefinition (SettingId),
    ScopeType         varchar(16)   NOT NULL,                -- Global|Server|Account|Character
    ScopeId           nvarchar(64)  NOT NULL DEFAULT N'',
    SavedValue        nvarchar(max) NULL,
    EffectiveValue    nvarchar(max) NULL,
    PendingActivation tinyint       NULL,                    -- non-null when a boundary apply is pending
    LastApplyResult   nvarchar(64)  NULL,                    -- null = never applied (AGENT.md §10)
    LastApplyAtUtc    datetime2(3)  NULL,
    SavedAtUtc        datetime2(3)  NOT NULL CONSTRAINT DF_SettingValue_SavedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_SettingValue_Scope UNIQUE (SettingId, ScopeType, ScopeId),
    CONSTRAINT CK_SettingValue_ScopeType CHECK (ScopeType IN ('Global','Server','Account','Character'))
);
GO

-- Audit trail for administrative/sensitive actions (AGENT.md §12)
IF OBJECT_ID(N'filter.AuditRecord', N'U') IS NULL
CREATE TABLE filter.AuditRecord
(
    AuditId    bigint        NOT NULL IDENTITY(1,1) PRIMARY KEY,
    ActorType  varchar(16)   NOT NULL,                     -- Operator|Plugin|System|GameServer|Client
    ActorId    nvarchar(128) NOT NULL,
    Action     nvarchar(128) NOT NULL,
    TargetType varchar(32)   NULL,
    TargetId   nvarchar(128) NULL,
    Detail     nvarchar(max) NULL,
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_AuditRecord_CreatedAt DEFAULT (SYSUTCDATETIME())
);
GO
CREATE NONCLUSTERED INDEX IX_AuditRecord_CreatedAt ON filter.AuditRecord (CreatedAtUtc DESC);
CREATE NONCLUSTERED INDEX IX_AuditRecord_Action ON filter.AuditRecord (Action, CreatedAtUtc DESC);
GO

-- Idempotent action queue (AGENT.md §12: no duplicate delivery, bounded retries, dead-letter)
IF OBJECT_ID(N'filter.ActionRequest', N'U') IS NULL
CREATE TABLE filter.ActionRequest
(
    RequestId        uniqueidentifier NOT NULL PRIMARY KEY CONSTRAINT DF_ActionRequest_ReqId DEFAULT (NEWID()),
    IdempotencyKey   nvarchar(128)    NOT NULL,
    ActionId         nvarchar(128)    NOT NULL,
    PrincipalId      nvarchar(128)    NOT NULL,
    Payload          nvarchar(max)    NULL,                   -- validated args; NEVER raw SQL from clients
    Status           tinyint          NOT NULL CONSTRAINT DF_ActionRequest_Status DEFAULT (0),
    ResultCode       int              NULL,
    RetryCount       int              NOT NULL CONSTRAINT DF_ActionRequest_Retry DEFAULT (0),
    CreatedAtUtc     datetime2(3)     NOT NULL CONSTRAINT DF_ActionRequest_CreatedAt DEFAULT (SYSUTCDATETIME()),
    ProcessedAtUtc   datetime2(3)     NULL,
    DeadLetterReason nvarchar(512)    NULL,
    CONSTRAINT UQ_ActionRequest_Idempotency UNIQUE (IdempotencyKey),
    CONSTRAINT CK_ActionRequest_Status CHECK (Status BETWEEN 0 AND 6)
);
GO
CREATE NONCLUSTERED INDEX IX_ActionRequest_Status_CreatedAt ON filter.ActionRequest (Status, CreatedAtUtc);
GO

-- Plugin metadata (discovered/lifecycle state; complements DuckSoup PluginManager)
IF OBJECT_ID(N'filter.PluginMetadata', N'U') IS NULL
CREATE TABLE filter.PluginMetadata
(
    PluginName   nvarchar(128) NOT NULL PRIMARY KEY,
    Version      nvarchar(32)  NOT NULL,
    Author       nvarchar(128) NULL,
    IsAutoStart  bit           NOT NULL CONSTRAINT DF_PluginMeta_AutoStart DEFAULT (0),
    Status       varchar(16)   NOT NULL CONSTRAINT DF_PluginMeta_Status DEFAULT ('Unknown'),
    LastSeenAtUtc datetime2(3) NOT NULL CONSTRAINT DF_PluginMeta_LastSeen DEFAULT (SYSUTCDATETIME())
);
GO

-- Licensing references (product-owner data; actual issuance/validation belongs to the Central Admin Panel)
IF OBJECT_ID(N'filter.Customer', N'U') IS NULL
CREATE TABLE filter.Customer
(
    CustomerId  int           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    DisplayName nvarchar(128) NOT NULL,
    Status      varchar(16)   NOT NULL CONSTRAINT DF_Customer_Status DEFAULT ('Active'),
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_Customer_CreatedAt DEFAULT (SYSUTCDATETIME())
);
GO

IF OBJECT_ID(N'filter.LicenseRef', N'U') IS NULL
CREATE TABLE filter.LicenseRef
(
    LicenseId     int           NOT NULL IDENTITY(1,1) PRIMARY KEY,
    CustomerId    int           NOT NULL
        CONSTRAINT FK_LicenseRef_Customer FOREIGN KEY REFERENCES filter.Customer (CustomerId),
    LicenseKeyHash char(64)     NOT NULL,                    -- SHA-256 of the license key; never store plaintext
    Status        varchar(16)   NOT NULL CONSTRAINT DF_LicenseRef_Status DEFAULT ('Issued'),
    IssuedAtUtc   datetime2(3)  NOT NULL CONSTRAINT DF_LicenseRef_IssuedAt DEFAULT (SYSUTCDATETIME()),
    ExpiresAtUtc  datetime2(3)  NULL
);
GO
CREATE NONCLUSTERED INDEX IX_LicenseRef_Customer ON filter.LicenseRef (CustomerId);
GO
