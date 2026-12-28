-- 0004_ducksoup_shared_product_db.sql
-- Co-locate product schemas with the ACTUAL DuckSoup 2.2.0 ProxyDb contract.
-- Read-only legacy preflight; additive platform objects/backfill only.
-- NEVER modifies dbo legacy tables/EF history or original SRO_VT_* databases.
IF DB_NAME() LIKE N'SRO[_]VT[_]%' OR DB_NAME() IN(N'master',N'model',N'msdb',N'tempdb')
    THROW 51400, 'A separate-from-game DuckSoup ProxyDb is required.', 1;
IF NOT (OBJECT_ID(N'dbo.__EFMigrationsHistory',N'U') IS NOT NULL
AND (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId IN (N'20230113152954_initial',N'20230113154739_2023_01_13_1',N'20230130080820_2023_01_30_1',N'20230802152022_2023_08_02_1'))=4
AND OBJECT_ID(N'dbo.Event',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'EventId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'Eventname' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'Crontime' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'Comment' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=1)
AND OBJECT_ID(N'dbo.GlobalSetting',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.GlobalSetting') AND c.name=N'SettingsId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.GlobalSetting') AND c.name=N'key' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.GlobalSetting') AND c.name=N'value' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND OBJECT_ID(N'dbo.Machine',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Machine') AND c.name=N'MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Machine') AND c.name=N'Address' AND t.name=N'nvarchar' AND c.max_length=30 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Machine') AND c.name=N'Notice' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=1)
AND OBJECT_ID(N'dbo.Service',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'ServiceId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'Name' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'ServerType' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'RemotePort' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'BindPort' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'ByteLimitation' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'AutoStart' AND t.name=N'bit' AND c.max_length=1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'LocalMachine_MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'RemoteMachine_MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'SpoofMachine_MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=1)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'SecurityType' AND t.name=N'tinyint' AND c.max_length=1 AND c.is_nullable=0)
AND OBJECT_ID(N'dbo.User',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'userId' AND t.name=N'uniqueidentifier' AND c.max_length=16 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'username' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'passwordHash' AND t.name=N'varbinary' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'passwordSalt' AND t.name=N'varbinary' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'tokenVersion' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'Role' AND t.name=N'tinyint' AND c.max_length=1 AND c.is_nullable=0)) THROW 51401, 'DuckSoup 2.2.0 legacy schema/history contract missing or mismatched.', 1;
GO
IF OBJECT_ID(N'platform.HostDatabaseContract',N'U') IS NULL
CREATE TABLE platform.HostDatabaseContract
(
    ContractKey varchar(32) NOT NULL PRIMARY KEY,
    ContractVersion int NOT NULL CONSTRAINT CK_HostContract_Version CHECK(ContractVersion=1),
    DatabaseName nvarchar(128) NOT NULL,
    HostApiVersion varchar(32) NOT NULL,
    RegisteredAtUtc datetime2(3) NOT NULL CONSTRAINT DF_HostContract_Registered DEFAULT(SYSUTCDATETIME())
);
IF EXISTS(SELECT 1 FROM platform.HostDatabaseContract WHERE ContractKey='ducksoup-proxy-v1' AND
    (ContractVersion<>1 OR DatabaseName<>DB_NAME() OR HostApiVersion<>'2.2.0-RELEASE'))
    THROW 51402, 'Existing host contract conflicts; no automatic identity rewrite.', 1;
IF NOT EXISTS(SELECT 1 FROM platform.HostDatabaseContract WHERE ContractKey='ducksoup-proxy-v1')
    INSERT platform.HostDatabaseContract(ContractKey,ContractVersion,DatabaseName,HostApiVersion)
    VALUES('ducksoup-proxy-v1',1,DB_NAME(),'2.2.0-RELEASE');
GO
IF OBJECT_ID(N'platform.DuckSoupInstallationBinding',N'U') IS NULL
CREATE TABLE platform.DuckSoupInstallationBinding
(
    InstallationId uniqueidentifier NOT NULL PRIMARY KEY,
    CustomerId int NOT NULL,
    ContractKey varchar(32) NOT NULL REFERENCES platform.HostDatabaseContract(ContractKey),
    DuckSoupMachineId int NULL REFERENCES dbo.Machine(MachineId),
    CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_DuckSoupBinding_Created DEFAULT(SYSUTCDATETIME()),
    CONSTRAINT FK_DuckSoupBinding_Tenant FOREIGN KEY(CustomerId,InstallationId) REFERENCES control.Installation(CustomerId,InstallationId),
    CONSTRAINT UQ_DuckSoupBinding_Tenant UNIQUE(CustomerId,InstallationId)
);
-- Preserve existing product installation identities; no guessed legacy-machine/owner/auth association.
INSERT platform.DuckSoupInstallationBinding(InstallationId,CustomerId,ContractKey)
SELECT i.InstallationId,i.CustomerId,'ducksoup-proxy-v1' FROM control.Installation i
WHERE NOT EXISTS(SELECT 1 FROM platform.DuckSoupInstallationBinding b WHERE b.InstallationId=i.InstallationId);
GO
