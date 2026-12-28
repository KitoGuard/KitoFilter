-- 0003_control_plane_identity_licensing.sql
-- Separate CMP/CAP audiences, server-owned sessions/grants, CAP licensing, durable operations/audit.
-- Product Filter DB ONLY. No SRO_VT_* tables or arbitrary game/player mutations.
-- All new control tables are additive. Live SQL Server execution/rollback still B-2.
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'control') EXEC(N'CREATE SCHEMA control;');
GO
IF OBJECT_ID(N'control.Installation', N'U') IS NULL
CREATE TABLE control.Installation
(
    InstallationId uniqueidentifier NOT NULL PRIMARY KEY,
    CustomerId int NOT NULL REFERENCES filter.Customer(CustomerId),
    DisplayName nvarchar(128) NOT NULL,
    Status varchar(16) NOT NULL CONSTRAINT DF_ControlInstallation_Status DEFAULT ('Active'),
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_ControlInstallation_Created DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_ControlInstallation_Customer UNIQUE(CustomerId, InstallationId),
    CONSTRAINT CK_ControlInstallation_Status CHECK(Status IN ('Active','Disabled'))
);
GO
IF OBJECT_ID(N'control.Operator', N'U') IS NULL
CREATE TABLE control.Operator
(
    PrincipalId uniqueidentifier NOT NULL PRIMARY KEY,
    Login nvarchar(128) NOT NULL,
    NormalizedLogin nvarchar(128) NOT NULL UNIQUE,
    PasswordSalt varbinary(32) NOT NULL,
    PasswordHash varbinary(64) NOT NULL,
    PasswordIterations int NOT NULL CONSTRAINT CK_ControlOperator_Iterations CHECK(PasswordIterations BETWEEN 100000 AND 1000000),
    Enabled bit NOT NULL CONSTRAINT DF_ControlOperator_Enabled DEFAULT (1),
    SecurityVersion int NOT NULL CONSTRAINT DF_ControlOperator_Version DEFAULT (1),
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_ControlOperator_Created DEFAULT (SYSUTCDATETIME())
);
GO
IF OBJECT_ID(N'control.OperatorGrant', N'U') IS NULL
CREATE TABLE control.OperatorGrant
(
    GrantId bigint NOT NULL IDENTITY PRIMARY KEY,
    PrincipalId uniqueidentifier NOT NULL REFERENCES control.Operator(PrincipalId),
    Role varchar(32) NOT NULL,
    CustomerId int NULL REFERENCES filter.Customer(CustomerId),
    InstallationId uniqueidentifier NULL,
    CONSTRAINT FK_ControlGrant_Installation FOREIGN KEY(CustomerId, InstallationId) REFERENCES control.Installation(CustomerId, InstallationId),
    CONSTRAINT UQ_ControlGrant_Scope UNIQUE(PrincipalId, Role, CustomerId, InstallationId),
    CONSTRAINT CK_ControlGrant_RoleScope CHECK
    (
        (Role IN ('CustomerViewer','CustomerOperator','CustomerAdmin') AND CustomerId IS NOT NULL) OR
        (Role IN ('CentralViewer','CentralSupport','LicenseManager','CentralOwner') AND CustomerId IS NULL AND InstallationId IS NULL)
    )
);
GO
IF OBJECT_ID(N'control.Session', N'U') IS NULL
CREATE TABLE control.Session
(
    SessionId uniqueidentifier NOT NULL PRIMARY KEY,
    PrincipalId uniqueidentifier NOT NULL REFERENCES control.Operator(PrincipalId),
    Audience varchar(16) NOT NULL CONSTRAINT CK_ControlSession_Audience CHECK(Audience IN ('Customer','Central')),
    TokenHash char(64) NOT NULL UNIQUE,
    SecurityVersion int NOT NULL,
    ExpiresAtUtc datetime2(3) NOT NULL,
    ElevatedUntilUtc datetime2(3) NULL,
    Revoked bit NOT NULL CONSTRAINT DF_ControlSession_Revoked DEFAULT(0),
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_ControlSession_Created DEFAULT(SYSUTCDATETIME())
);
GO
-- Add a tenant-qualified candidate key without changing any original 0001 column/data.
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name=N'UQ_ControlLicenseRef_Tenant')
    ALTER TABLE filter.LicenseRef ADD CONSTRAINT UQ_ControlLicenseRef_Tenant UNIQUE(LicenseId,CustomerId);
GO
IF OBJECT_ID(N'control.LicenseBinding', N'U') IS NULL
CREATE TABLE control.LicenseBinding
(
    LicenseId int NOT NULL PRIMARY KEY REFERENCES filter.LicenseRef(LicenseId),
    CustomerId int NOT NULL,
    InstallationId uniqueidentifier NOT NULL,
    CONSTRAINT FK_ControlLicense_Tenant FOREIGN KEY(LicenseId,CustomerId) REFERENCES filter.LicenseRef(LicenseId,CustomerId),
    CONSTRAINT FK_ControlLicense_Installation FOREIGN KEY(CustomerId,InstallationId) REFERENCES control.Installation(CustomerId,InstallationId),
    IssuedBy uniqueidentifier NOT NULL REFERENCES control.Operator(PrincipalId),
    RevokedAtUtc datetime2(3) NULL
);
GO
IF OBJECT_ID(N'control.LicenseEntitlement', N'U') IS NULL
CREATE TABLE control.LicenseEntitlement
(
    LicenseId int NOT NULL REFERENCES control.LicenseBinding(LicenseId),
    FeatureId nvarchar(16) NOT NULL,
    CONSTRAINT PK_ControlEntitlement PRIMARY KEY(LicenseId, FeatureId)
);
GO
IF OBJECT_ID(N'control.Operation', N'U') IS NULL
CREATE TABLE control.Operation
(
    OperationId uniqueidentifier NOT NULL PRIMARY KEY,
    Audience varchar(16) NOT NULL CONSTRAINT CK_ControlOperation_Audience CHECK(Audience IN ('Customer','Central')),
    PrincipalId uniqueidentifier NOT NULL REFERENCES control.Operator(PrincipalId),
    -- Scope is mandatory for CMP. CAP operations use NULL scope for key uniqueness per principal/audience.
    CustomerId int NULL REFERENCES filter.Customer(CustomerId),
    InstallationId uniqueidentifier NULL,
    IdempotencyKey nvarchar(128) NOT NULL,
    PayloadHash char(64) NOT NULL,
    OperationKind varchar(32) NOT NULL,
    State varchar(16) NOT NULL CONSTRAINT CK_ControlOperation_State CHECK(State IN ('Pending','Succeeded','SavedPending','Failed','Rejected','InDoubt')),
    ResultJson nvarchar(max) NOT NULL,
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_ControlOperation_Created DEFAULT(SYSUTCDATETIME()),
    UpdatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_ControlOperation_Updated DEFAULT(SYSUTCDATETIME()),
    CONSTRAINT FK_ControlOperation_Installation FOREIGN KEY(CustomerId, InstallationId) REFERENCES control.Installation(CustomerId, InstallationId),
    CONSTRAINT UQ_ControlOperation_Key UNIQUE(Audience, PrincipalId, CustomerId, InstallationId, IdempotencyKey),
    CONSTRAINT CK_ControlOperation_Scope CHECK((Audience='Customer' AND CustomerId IS NOT NULL AND InstallationId IS NOT NULL) OR
        (Audience='Central' AND CustomerId IS NULL AND InstallationId IS NULL))
);
GO
IF OBJECT_ID(N'control.Audit', N'U') IS NULL
CREATE TABLE control.Audit
(
    AuditId uniqueidentifier NOT NULL PRIMARY KEY,
    PrincipalId uniqueidentifier NULL,
    Audience varchar(16) NOT NULL,
    CustomerId int NULL,
    InstallationId uniqueidentifier NULL,
    Action nvarchar(64) NOT NULL,
    Outcome nvarchar(64) NOT NULL,
    OperationId uniqueidentifier NULL,
    AtUtc datetime2(3) NOT NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_ControlAudit_Scope' AND object_id=OBJECT_ID(N'control.Audit'))
    CREATE INDEX IX_ControlAudit_Scope ON control.Audit(Audience, CustomerId, InstallationId, AtUtc DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_ControlSession_Expiry' AND object_id=OBJECT_ID(N'control.Session'))
    CREATE INDEX IX_ControlSession_Expiry ON control.Session(ExpiresAtUtc);
GO
-- Grant definitions/DB provisioning are operator tooling responsibilities, not a public registration endpoint.
-- Production DB principals: CMP cannot INSERT/UPDATE customer/license/grant tables; CAP cannot write game DBs.
