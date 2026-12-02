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
CREATE TABLE [AspNetRoles] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetUsers] (
    [Id] uniqueidentifier NOT NULL,
    [DisplayName] nvarchar(200) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] uniqueidentifier NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id])
);

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] uniqueidentifier NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [AspNetUserRoles] (
    [UserId] uniqueidentifier NOT NULL,
    [RoleId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [AspNetUserTokens] (
    [UserId] uniqueidentifier NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [AuditLogs] (
    [Id] uniqueidentifier NOT NULL,
    [OccurredAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [ActorUserId] uniqueidentifier NULL,
    [EventType] nvarchar(100) NOT NULL,
    [EntityType] nvarchar(100) NOT NULL,
    [EntityId] uniqueidentifier NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_AuditLogs_Description] CHECK (LEN(LTRIM(RTRIM([Description]))) > 0),
    CONSTRAINT [CK_AuditLogs_EntityType] CHECK (LEN(LTRIM(RTRIM([EntityType]))) > 0),
    CONSTRAINT [CK_AuditLogs_EventType] CHECK (LEN(LTRIM(RTRIM([EventType]))) > 0),
    CONSTRAINT [FK_AuditLogs_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [Customers] (
    [Id] uniqueidentifier NOT NULL,
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [Phone] nvarchar(30) NOT NULL,
    [Email] nvarchar(254) NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    CONSTRAINT [PK_Customers] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Customers_FirstName] CHECK (LEN(LTRIM(RTRIM([FirstName]))) > 0),
    CONSTRAINT [CK_Customers_LastName] CHECK (LEN(LTRIM(RTRIM([LastName]))) > 0),
    CONSTRAINT [CK_Customers_Phone] CHECK (LEN(LTRIM(RTRIM([Phone]))) > 0),
    CONSTRAINT [CK_Customers_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [FK_Customers_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_Customers_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [Drivers] (
    [Id] uniqueidentifier NOT NULL,
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [Phone] nvarchar(30) NOT NULL,
    [LicenseNumber] nvarchar(50) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    CONSTRAINT [PK_Drivers] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Drivers_FirstName] CHECK (LEN(LTRIM(RTRIM([FirstName]))) > 0),
    CONSTRAINT [CK_Drivers_LastName] CHECK (LEN(LTRIM(RTRIM([LastName]))) > 0),
    CONSTRAINT [CK_Drivers_LicenseNumber] CHECK (LEN(LTRIM(RTRIM([LicenseNumber]))) > 0),
    CONSTRAINT [CK_Drivers_Phone] CHECK (LEN(LTRIM(RTRIM([Phone]))) > 0),
    CONSTRAINT [CK_Drivers_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [FK_Drivers_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_Drivers_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [ExpenseCategories] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    CONSTRAINT [PK_ExpenseCategories] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ExpenseCategories_Name] CHECK (LEN(LTRIM(RTRIM([Name]))) > 0),
    CONSTRAINT [CK_ExpenseCategories_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [FK_ExpenseCategories_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ExpenseCategories_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [Vehicles] (
    [Id] uniqueidentifier NOT NULL,
    [LicensePlate] nvarchar(20) NOT NULL,
    [Description] nvarchar(200) NOT NULL,
    [Capacity] int NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    CONSTRAINT [PK_Vehicles] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Vehicles_Capacity] CHECK ([Capacity] > 0),
    CONSTRAINT [CK_Vehicles_Description] CHECK (LEN(LTRIM(RTRIM([Description]))) > 0),
    CONSTRAINT [CK_Vehicles_LicensePlate] CHECK (LEN(LTRIM(RTRIM([LicensePlate]))) > 0),
    CONSTRAINT [CK_Vehicles_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [FK_Vehicles_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_Vehicles_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id])
);

CREATE TABLE [TransportServices] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(30) NOT NULL,
    [CustomerId] uniqueidentifier NOT NULL,
    [TripType] varchar(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [Status] varchar(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [PassengerCount] int NOT NULL,
    [AgreedAmount] decimal(18,2) NOT NULL,
    [Currency] varchar(3) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    CONSTRAINT [PK_TransportServices] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_TransportServices_Amount] CHECK ([AgreedAmount] > 0),
    CONSTRAINT [CK_TransportServices_Code] CHECK (LEN(LTRIM(RTRIM([Code]))) > 0),
    CONSTRAINT [CK_TransportServices_Currency] CHECK ([Currency] IN ('DOP', 'USD')),
    CONSTRAINT [CK_TransportServices_Passengers] CHECK ([PassengerCount] > 0),
    CONSTRAINT [CK_TransportServices_Status] CHECK ([Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled')),
    CONSTRAINT [CK_TransportServices_TripType] CHECK ([TripType] IN ('OneWay', 'RoundTrip')),
    CONSTRAINT [CK_TransportServices_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [FK_TransportServices_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_TransportServices_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_TransportServices_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Customers] ([Id])
);

CREATE TABLE [AccountsPayable] (
    [Id] uniqueidentifier NOT NULL,
    [CreditorName] nvarchar(200) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [TransportServiceId] uniqueidentifier NULL,
    [DueDate] date NULL,
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Currency] varchar(3) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [IsVoided] bit NOT NULL DEFAULT CAST(0 AS bit),
    [VoidedAt] datetimeoffset NULL,
    [VoidedByUserId] uniqueidentifier NULL,
    [VoidReason] nvarchar(500) NULL,
    CONSTRAINT [PK_AccountsPayable] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_AccountsPayable_Id_Currency] UNIQUE ([Id], [Currency]),
    CONSTRAINT [CK_AccountsPayable_Amount] CHECK ([Amount] > 0),
    CONSTRAINT [CK_AccountsPayable_CreditorName] CHECK (LEN(LTRIM(RTRIM([CreditorName]))) > 0),
    CONSTRAINT [CK_AccountsPayable_Currency] CHECK ([Currency] IN ('DOP', 'USD')),
    CONSTRAINT [CK_AccountsPayable_Description] CHECK (LEN(LTRIM(RTRIM([Description]))) > 0),
    CONSTRAINT [CK_AccountsPayable_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [CK_AccountsPayable_Void] CHECK (([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)),
    CONSTRAINT [FK_AccountsPayable_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_AccountsPayable_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_AccountsPayable_AspNetUsers_VoidedByUserId] FOREIGN KEY ([VoidedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_AccountsPayable_TransportServices_TransportServiceId] FOREIGN KEY ([TransportServiceId]) REFERENCES [TransportServices] ([Id])
);

CREATE TABLE [AccountsReceivable] (
    [Id] uniqueidentifier NOT NULL,
    [TransportServiceId] uniqueidentifier NOT NULL,
    [DueDate] date NULL,
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Currency] varchar(3) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [IsVoided] bit NOT NULL DEFAULT CAST(0 AS bit),
    [VoidedAt] datetimeoffset NULL,
    [VoidedByUserId] uniqueidentifier NULL,
    [VoidReason] nvarchar(500) NULL,
    CONSTRAINT [PK_AccountsReceivable] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_AccountsReceivable_Id_Currency] UNIQUE ([Id], [Currency]),
    CONSTRAINT [CK_AccountsReceivable_Amount] CHECK ([Amount] > 0),
    CONSTRAINT [CK_AccountsReceivable_Currency] CHECK ([Currency] IN ('DOP', 'USD')),
    CONSTRAINT [CK_AccountsReceivable_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [CK_AccountsReceivable_Void] CHECK (([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)),
    CONSTRAINT [FK_AccountsReceivable_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_AccountsReceivable_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_AccountsReceivable_AspNetUsers_VoidedByUserId] FOREIGN KEY ([VoidedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_AccountsReceivable_TransportServices_TransportServiceId] FOREIGN KEY ([TransportServiceId]) REFERENCES [TransportServices] ([Id])
);

CREATE TABLE [ServiceLegs] (
    [Id] uniqueidentifier NOT NULL,
    [TransportServiceId] uniqueidentifier NOT NULL,
    [LegType] varchar(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [Origin] nvarchar(200) NOT NULL,
    [Destination] nvarchar(200) NOT NULL,
    [DepartureAt] datetimeoffset NOT NULL,
    [ArrivalAt] datetimeoffset NOT NULL,
    [DriverId] uniqueidentifier NULL,
    [VehicleId] uniqueidentifier NULL,
    [Status] varchar(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    CONSTRAINT [PK_ServiceLegs] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ServiceLegs_ConfirmedAssignment] CHECK ([Status] NOT IN ('Confirmed', 'InProgress', 'Completed') OR ([DriverId] IS NOT NULL AND [VehicleId] IS NOT NULL)),
    CONSTRAINT [CK_ServiceLegs_Destination] CHECK (LEN(LTRIM(RTRIM([Destination]))) > 0),
    CONSTRAINT [CK_ServiceLegs_LegType] CHECK ([LegType] IN ('Outbound', 'Return')),
    CONSTRAINT [CK_ServiceLegs_Origin] CHECK (LEN(LTRIM(RTRIM([Origin]))) > 0),
    CONSTRAINT [CK_ServiceLegs_Schedule] CHECK ([ArrivalAt] > [DepartureAt]),
    CONSTRAINT [CK_ServiceLegs_Status] CHECK ([Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled')),
    CONSTRAINT [CK_ServiceLegs_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [FK_ServiceLegs_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ServiceLegs_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ServiceLegs_Drivers_DriverId] FOREIGN KEY ([DriverId]) REFERENCES [Drivers] ([Id]),
    CONSTRAINT [FK_ServiceLegs_TransportServices_TransportServiceId] FOREIGN KEY ([TransportServiceId]) REFERENCES [TransportServices] ([Id]),
    CONSTRAINT [FK_ServiceLegs_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [Vehicles] ([Id])
);

CREATE TABLE [ExpenseTransactions] (
    [Id] uniqueidentifier NOT NULL,
    [AccountPayableId] uniqueidentifier NULL,
    [TransportServiceId] uniqueidentifier NULL,
    [ExpenseCategoryId] uniqueidentifier NOT NULL,
    [OccurredAt] datetimeoffset NOT NULL,
    [PaymentMethod] varchar(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Currency] varchar(3) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [IsVoided] bit NOT NULL DEFAULT CAST(0 AS bit),
    [VoidedAt] datetimeoffset NULL,
    [VoidedByUserId] uniqueidentifier NULL,
    [VoidReason] nvarchar(500) NULL,
    CONSTRAINT [PK_ExpenseTransactions] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ExpenseTransactions_Amount] CHECK ([Amount] > 0),
    CONSTRAINT [CK_ExpenseTransactions_Association] CHECK ([AccountPayableId] IS NULL OR [TransportServiceId] IS NULL),
    CONSTRAINT [CK_ExpenseTransactions_Currency] CHECK ([Currency] IN ('DOP', 'USD')),
    CONSTRAINT [CK_ExpenseTransactions_Description] CHECK (LEN(LTRIM(RTRIM([Description]))) > 0),
    CONSTRAINT [CK_ExpenseTransactions_PaymentMethod] CHECK ([PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other')),
    CONSTRAINT [CK_ExpenseTransactions_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [CK_ExpenseTransactions_Void] CHECK (([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)),
    CONSTRAINT [FK_ExpenseTransactions_AccountsPayable_AccountPayableId_Currency] FOREIGN KEY ([AccountPayableId], [Currency]) REFERENCES [AccountsPayable] ([Id], [Currency]),
    CONSTRAINT [FK_ExpenseTransactions_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ExpenseTransactions_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ExpenseTransactions_AspNetUsers_VoidedByUserId] FOREIGN KEY ([VoidedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ExpenseTransactions_ExpenseCategories_ExpenseCategoryId] FOREIGN KEY ([ExpenseCategoryId]) REFERENCES [ExpenseCategories] ([Id]),
    CONSTRAINT [FK_ExpenseTransactions_TransportServices_TransportServiceId] FOREIGN KEY ([TransportServiceId]) REFERENCES [TransportServices] ([Id])
);

CREATE TABLE [IncomeTransactions] (
    [Id] uniqueidentifier NOT NULL,
    [AccountReceivableId] uniqueidentifier NULL,
    [TransportServiceId] uniqueidentifier NULL,
    [OccurredAt] datetimeoffset NOT NULL,
    [PaymentMethod] varchar(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAt] datetimeoffset NULL,
    [UpdatedByUserId] uniqueidentifier NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Currency] varchar(3) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [IsVoided] bit NOT NULL DEFAULT CAST(0 AS bit),
    [VoidedAt] datetimeoffset NULL,
    [VoidedByUserId] uniqueidentifier NULL,
    [VoidReason] nvarchar(500) NULL,
    CONSTRAINT [PK_IncomeTransactions] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_IncomeTransactions_Amount] CHECK ([Amount] > 0),
    CONSTRAINT [CK_IncomeTransactions_Association] CHECK ([AccountReceivableId] IS NULL OR [TransportServiceId] IS NULL),
    CONSTRAINT [CK_IncomeTransactions_Currency] CHECK ([Currency] IN ('DOP', 'USD')),
    CONSTRAINT [CK_IncomeTransactions_Description] CHECK (LEN(LTRIM(RTRIM([Description]))) > 0),
    CONSTRAINT [CK_IncomeTransactions_PaymentMethod] CHECK ([PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other')),
    CONSTRAINT [CK_IncomeTransactions_UpdateAudit] CHECK (([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL),
    CONSTRAINT [CK_IncomeTransactions_Void] CHECK (([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)),
    CONSTRAINT [FK_IncomeTransactions_AccountsReceivable_AccountReceivableId_Currency] FOREIGN KEY ([AccountReceivableId], [Currency]) REFERENCES [AccountsReceivable] ([Id], [Currency]),
    CONSTRAINT [FK_IncomeTransactions_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_IncomeTransactions_AspNetUsers_UpdatedByUserId] FOREIGN KEY ([UpdatedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_IncomeTransactions_AspNetUsers_VoidedByUserId] FOREIGN KEY ([VoidedByUserId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_IncomeTransactions_TransportServices_TransportServiceId] FOREIGN KEY ([TransportServiceId]) REFERENCES [TransportServices] ([Id])
);

CREATE INDEX [IX_AccountsPayable_CreatedByUserId] ON [AccountsPayable] ([CreatedByUserId]);

CREATE INDEX [IX_AccountsPayable_TransportServiceId] ON [AccountsPayable] ([TransportServiceId]);

CREATE INDEX [IX_AccountsPayable_UpdatedByUserId] ON [AccountsPayable] ([UpdatedByUserId]);

CREATE INDEX [IX_AccountsPayable_VoidedByUserId] ON [AccountsPayable] ([VoidedByUserId]);

CREATE INDEX [IX_AccountsReceivable_CreatedByUserId] ON [AccountsReceivable] ([CreatedByUserId]);

CREATE UNIQUE INDEX [IX_AccountsReceivable_TransportServiceId] ON [AccountsReceivable] ([TransportServiceId]);

CREATE INDEX [IX_AccountsReceivable_UpdatedByUserId] ON [AccountsReceivable] ([UpdatedByUserId]);

CREATE INDEX [IX_AccountsReceivable_VoidedByUserId] ON [AccountsReceivable] ([VoidedByUserId]);

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

CREATE INDEX [IX_AuditLogs_ActorUserId] ON [AuditLogs] ([ActorUserId]);

CREATE INDEX [IX_AuditLogs_EntityType_EntityId_OccurredAt] ON [AuditLogs] ([EntityType], [EntityId], [OccurredAt]);

CREATE INDEX [IX_AuditLogs_OccurredAt] ON [AuditLogs] ([OccurredAt]);

CREATE INDEX [IX_Customers_CreatedByUserId] ON [Customers] ([CreatedByUserId]);

CREATE INDEX [IX_Customers_UpdatedByUserId] ON [Customers] ([UpdatedByUserId]);

CREATE INDEX [IX_Drivers_CreatedByUserId] ON [Drivers] ([CreatedByUserId]);

CREATE INDEX [IX_Drivers_UpdatedByUserId] ON [Drivers] ([UpdatedByUserId]);

CREATE INDEX [IX_ExpenseCategories_CreatedByUserId] ON [ExpenseCategories] ([CreatedByUserId]);

CREATE INDEX [IX_ExpenseCategories_UpdatedByUserId] ON [ExpenseCategories] ([UpdatedByUserId]);

CREATE INDEX [IX_ExpenseTransactions_AccountPayableId_Currency] ON [ExpenseTransactions] ([AccountPayableId], [Currency]);

CREATE INDEX [IX_ExpenseTransactions_CreatedByUserId] ON [ExpenseTransactions] ([CreatedByUserId]);

CREATE INDEX [IX_ExpenseTransactions_ExpenseCategoryId] ON [ExpenseTransactions] ([ExpenseCategoryId]);

CREATE INDEX [IX_ExpenseTransactions_OccurredAt] ON [ExpenseTransactions] ([OccurredAt]);

CREATE INDEX [IX_ExpenseTransactions_TransportServiceId] ON [ExpenseTransactions] ([TransportServiceId]);

CREATE INDEX [IX_ExpenseTransactions_UpdatedByUserId] ON [ExpenseTransactions] ([UpdatedByUserId]);

CREATE INDEX [IX_ExpenseTransactions_VoidedByUserId] ON [ExpenseTransactions] ([VoidedByUserId]);

CREATE INDEX [IX_IncomeTransactions_AccountReceivableId_Currency] ON [IncomeTransactions] ([AccountReceivableId], [Currency]);

CREATE INDEX [IX_IncomeTransactions_CreatedByUserId] ON [IncomeTransactions] ([CreatedByUserId]);

CREATE INDEX [IX_IncomeTransactions_OccurredAt] ON [IncomeTransactions] ([OccurredAt]);

CREATE INDEX [IX_IncomeTransactions_TransportServiceId] ON [IncomeTransactions] ([TransportServiceId]);

CREATE INDEX [IX_IncomeTransactions_UpdatedByUserId] ON [IncomeTransactions] ([UpdatedByUserId]);

CREATE INDEX [IX_IncomeTransactions_VoidedByUserId] ON [IncomeTransactions] ([VoidedByUserId]);

CREATE INDEX [IX_ServiceLegs_CreatedByUserId] ON [ServiceLegs] ([CreatedByUserId]);

CREATE INDEX [IX_ServiceLegs_DriverId_DepartureAt_ArrivalAt] ON [ServiceLegs] ([DriverId], [DepartureAt], [ArrivalAt]);

CREATE UNIQUE INDEX [IX_ServiceLegs_TransportServiceId_LegType] ON [ServiceLegs] ([TransportServiceId], [LegType]);

CREATE INDEX [IX_ServiceLegs_UpdatedByUserId] ON [ServiceLegs] ([UpdatedByUserId]);

CREATE INDEX [IX_ServiceLegs_VehicleId_DepartureAt_ArrivalAt] ON [ServiceLegs] ([VehicleId], [DepartureAt], [ArrivalAt]);

CREATE UNIQUE INDEX [IX_TransportServices_Code] ON [TransportServices] ([Code]);

CREATE INDEX [IX_TransportServices_CreatedByUserId] ON [TransportServices] ([CreatedByUserId]);

CREATE INDEX [IX_TransportServices_CustomerId] ON [TransportServices] ([CustomerId]);

CREATE INDEX [IX_TransportServices_UpdatedByUserId] ON [TransportServices] ([UpdatedByUserId]);

CREATE INDEX [IX_Vehicles_CreatedByUserId] ON [Vehicles] ([CreatedByUserId]);

CREATE UNIQUE INDEX [IX_Vehicles_LicensePlate] ON [Vehicles] ([LicensePlate]);

CREATE INDEX [IX_Vehicles_UpdatedByUserId] ON [Vehicles] ([UpdatedByUserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202112711_InitialDomainModel', N'10.0.15');

COMMIT;
GO

