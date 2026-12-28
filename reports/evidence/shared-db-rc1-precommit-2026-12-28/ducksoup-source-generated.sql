-- SOURCE GENERATED / NOT EXECUTED. For a NEW isolated DuckSoup ProxyDb only.
-- WARNING: original 202308 migration drops Blacklist/Whitelist; never apply blindly to an existing DB.
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE TABLE [Blacklist] (
        [BlacklistId] int NOT NULL IDENTITY,
        [MsgId] int NOT NULL,
        [ServerType] int NOT NULL,
        [Comment] nvarchar(max) NULL,
        CONSTRAINT [PK_dbo.Blacklist] PRIMARY KEY ([BlacklistId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE TABLE [Event] (
        [EventId] int NOT NULL IDENTITY,
        [Eventname] nvarchar(max) NOT NULL,
        [Crontime] nvarchar(max) NOT NULL,
        [Comment] nvarchar(max) NULL,
        CONSTRAINT [PK_dbo.Event] PRIMARY KEY ([EventId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE TABLE [GlobalSetting] (
        [SettingsId] int NOT NULL IDENTITY,
        [key] nvarchar(max) NOT NULL,
        [value] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_dbo.GlobalSetting] PRIMARY KEY ([SettingsId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE TABLE [Machine] (
        [MachineId] int NOT NULL IDENTITY,
        [Address] nvarchar(15) NOT NULL,
        [Notice] nvarchar(max) NULL,
        CONSTRAINT [PK_dbo.Machine] PRIMARY KEY ([MachineId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE TABLE [Whitelist] (
        [WhitelistId] int NOT NULL IDENTITY,
        [MsgId] int NOT NULL,
        [ServerType] int NOT NULL,
        [Comment] nvarchar(max) NULL,
        CONSTRAINT [PK_dbo.Whitelist] PRIMARY KEY ([WhitelistId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE TABLE [Service] (
        [ServiceId] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [ServerType] int NOT NULL,
        [RemotePort] int NOT NULL,
        [BindPort] int NOT NULL,
        [ByteLimitation] int NOT NULL,
        [AutoStart] bit NOT NULL,
        [LocalMachine_MachineId] int NOT NULL,
        [RemoteMachine_MachineId] int NOT NULL,
        [SpoofMachine_MachineId] int NULL,
        CONSTRAINT [PK_dbo.Service] PRIMARY KEY ([ServiceId]),
        CONSTRAINT [FK_dbo.Service_dbo.Machine_LocalMachine_MachineId] FOREIGN KEY ([LocalMachine_MachineId]) REFERENCES [Machine] ([MachineId]),
        CONSTRAINT [FK_dbo.Service_dbo.Machine_RemoteMachine_MachineId] FOREIGN KEY ([RemoteMachine_MachineId]) REFERENCES [Machine] ([MachineId]),
        CONSTRAINT [FK_dbo.Service_dbo.Machine_SpoofMachine_MachineId] FOREIGN KEY ([SpoofMachine_MachineId]) REFERENCES [Machine] ([MachineId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE INDEX [IX_LocalMachine_MachineId] ON [Service] ([LocalMachine_MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE INDEX [IX_RemoteMachine_MachineId] ON [Service] ([RemoteMachine_MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    CREATE INDEX [IX_SpoofMachine_MachineId] ON [Service] ([SpoofMachine_MachineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113152954_initial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20230113152954_initial', N'10.0.0-preview.6.25358.103');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113154739_2023_01_13_1'
)
BEGIN
    CREATE TABLE [User] (
        [userId] uniqueidentifier NOT NULL,
        [username] nvarchar(max) NOT NULL,
        [passwordHash] varbinary(max) NOT NULL,
        [passwordSalt] varbinary(max) NOT NULL,
        [tokenVersion] int NOT NULL,
        CONSTRAINT [PK_dbo.User] PRIMARY KEY ([userId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230113154739_2023_01_13_1'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20230113154739_2023_01_13_1', N'10.0.0-preview.6.25358.103');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230130080820_2023_01_30_1'
)
BEGIN
    ALTER TABLE [User] ADD [Role] tinyint NOT NULL DEFAULT CAST(10 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230130080820_2023_01_30_1'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20230130080820_2023_01_30_1', N'10.0.0-preview.6.25358.103');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230802152022_2023_08_02_1'
)
BEGIN
    DROP TABLE [Blacklist];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230802152022_2023_08_02_1'
)
BEGIN
    DROP TABLE [Whitelist];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230802152022_2023_08_02_1'
)
BEGIN
    ALTER TABLE [Service] ADD [SecurityType] tinyint NOT NULL DEFAULT CAST(0 AS tinyint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20230802152022_2023_08_02_1'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20230802152022_2023_08_02_1', N'10.0.0-preview.6.25358.103');
END;

COMMIT;
GO

