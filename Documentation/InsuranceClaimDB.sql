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
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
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
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(128) NOT NULL,
        [ProviderKey] nvarchar(128) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(128) NOT NULL,
        [Name] nvarchar(128) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'00000000000000_CreateIdentitySchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'00000000000000_CreateIdentitySchema', N'9.0.23');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [CreatedAt] datetimeoffset NOT NULL DEFAULT '0001-01-01T00:00:00.0000000+00:00';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [FullName] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [PolicyTypes] (
        [PolicyTypeId] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        CONSTRAINT [PK_PolicyTypes] PRIMARY KEY ([PolicyTypeId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [Policies] (
        [PolicyId] int NOT NULL IDENTITY,
        [PolicyNumber] nvarchar(50) NOT NULL,
        [PolicyTypeId] int NOT NULL,
        [PolicyholderId] nvarchar(450) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [CoverageLimit] decimal(18,2) NOT NULL,
        [RemainingLimit] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Policies] PRIMARY KEY ([PolicyId]),
        CONSTRAINT [CK_Policies_CoverageLimit] CHECK ([CoverageLimit] > 0),
        CONSTRAINT [CK_Policies_DateRange] CHECK ([EndDate] >= [StartDate]),
        CONSTRAINT [CK_Policies_RemainingLimit] CHECK ([RemainingLimit] >= 0 AND [RemainingLimit] <= [CoverageLimit]),
        CONSTRAINT [CK_Policies_Status] CHECK ([Status] IN (1, 2, 3)),
        CONSTRAINT [FK_Policies_AspNetUsers_PolicyholderId] FOREIGN KEY ([PolicyholderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Policies_PolicyTypes_PolicyTypeId] FOREIGN KEY ([PolicyTypeId]) REFERENCES [PolicyTypes] ([PolicyTypeId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [Claims] (
        [ClaimId] int NOT NULL IDENTITY,
        [ClaimReference] nvarchar(50) NOT NULL,
        [PolicyId] int NOT NULL,
        [IncidentDate] date NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [ClaimAmount] decimal(18,2) NOT NULL,
        [ApprovedAmount] decimal(18,2) NULL,
        [Status] int NOT NULL,
        [AssignedReviewerId] nvarchar(450) NULL,
        [AssignedAt] datetimeoffset NULL,
        [DecidedById] nvarchar(450) NULL,
        [DecisionReason] nvarchar(1000) NULL,
        [DecidedAt] datetimeoffset NULL,
        [SubmissionVersion] int NOT NULL,
        [SubmittedAt] datetimeoffset NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Claims] PRIMARY KEY ([ClaimId]),
        CONSTRAINT [CK_Claims_ApprovedAmount] CHECK ([ApprovedAmount] IS NULL OR ([ApprovedAmount] > 0 AND [ApprovedAmount] <= [ClaimAmount])),
        CONSTRAINT [CK_Claims_ClaimAmount] CHECK ([ClaimAmount] > 0),
        CONSTRAINT [CK_Claims_Status] CHECK ([Status] BETWEEN 0 AND 8),
        CONSTRAINT [CK_Claims_SubmissionVersion] CHECK ([SubmissionVersion] >= 0),
        CONSTRAINT [FK_Claims_AspNetUsers_AssignedReviewerId] FOREIGN KEY ([AssignedReviewerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Claims_AspNetUsers_DecidedById] FOREIGN KEY ([DecidedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Claims_Policies_PolicyId] FOREIGN KEY ([PolicyId]) REFERENCES [Policies] ([PolicyId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [ClaimReviews] (
        [ClaimReviewId] int NOT NULL IDENTITY,
        [ClaimId] int NOT NULL,
        [ReviewerId] nvarchar(450) NOT NULL,
        [Decision] int NOT NULL,
        [Remarks] nvarchar(1000) NOT NULL,
        [ReviewedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ClaimReviews] PRIMARY KEY ([ClaimReviewId]),
        CONSTRAINT [CK_ClaimReviews_Decision] CHECK ([Decision] IN (1, 2, 3)),
        CONSTRAINT [FK_ClaimReviews_AspNetUsers_ReviewerId] FOREIGN KEY ([ReviewerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimReviews_Claims_ClaimId] FOREIGN KEY ([ClaimId]) REFERENCES [Claims] ([ClaimId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [ClaimStatusHistories] (
        [ClaimStatusHistoryId] int NOT NULL IDENTITY,
        [ClaimId] int NOT NULL,
        [PreviousStatus] int NULL,
        [NewStatus] int NOT NULL,
        [ChangedById] nvarchar(450) NULL,
        [Remarks] nvarchar(1000) NULL,
        [ChangedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ClaimStatusHistories] PRIMARY KEY ([ClaimStatusHistoryId]),
        CONSTRAINT [CK_ClaimStatusHistories_NewStatus] CHECK ([NewStatus] BETWEEN 0 AND 8),
        CONSTRAINT [CK_ClaimStatusHistories_PreviousStatus] CHECK ([PreviousStatus] IS NULL OR [PreviousStatus] BETWEEN 0 AND 8),
        CONSTRAINT [FK_ClaimStatusHistories_AspNetUsers_ChangedById] FOREIGN KEY ([ChangedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimStatusHistories_Claims_ClaimId] FOREIGN KEY ([ClaimId]) REFERENCES [Claims] ([ClaimId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [ClaimSubmissions] (
        [SubmissionId] uniqueidentifier NOT NULL,
        [ClaimId] int NOT NULL,
        [AttemptNumber] int NOT NULL,
        [RequestBlobName] nvarchar(1024) NOT NULL,
        [Status] int NOT NULL,
        [ResultMessage] nvarchar(1000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [ProcessedAt] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ClaimSubmissions] PRIMARY KEY ([SubmissionId]),
        CONSTRAINT [AK_ClaimSubmissions_ClaimId_SubmissionId] UNIQUE ([ClaimId], [SubmissionId]),
        CONSTRAINT [CK_ClaimSubmissions_AttemptNumber] CHECK ([AttemptNumber] > 0),
        CONSTRAINT [CK_ClaimSubmissions_Status] CHECK ([Status] BETWEEN 0 AND 4),
        CONSTRAINT [FK_ClaimSubmissions_Claims_ClaimId] FOREIGN KEY ([ClaimId]) REFERENCES [Claims] ([ClaimId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE TABLE [ClaimDocuments] (
        [ClaimDocumentId] int NOT NULL IDENTITY,
        [ClaimId] int NOT NULL,
        [SubmissionId] uniqueidentifier NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [BlobName] nvarchar(1024) NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [UploadedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ClaimDocuments] PRIMARY KEY ([ClaimDocumentId]),
        CONSTRAINT [CK_ClaimDocuments_FileSize] CHECK ([FileSizeBytes] > 0),
        CONSTRAINT [FK_ClaimDocuments_ClaimSubmissions_ClaimId_SubmissionId] FOREIGN KEY ([ClaimId], [SubmissionId]) REFERENCES [ClaimSubmissions] ([ClaimId], [SubmissionId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimDocuments_Claims_ClaimId] FOREIGN KEY ([ClaimId]) REFERENCES [Claims] ([ClaimId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUsers_IsActive] ON [AspNetUsers] ([IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClaimDocuments_ClaimId_SubmissionId] ON [ClaimDocuments] ([ClaimId], [SubmissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClaimReviews_ClaimId_ReviewedAt] ON [ClaimReviews] ([ClaimId], [ReviewedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClaimReviews_ReviewerId] ON [ClaimReviews] ([ReviewerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Claims_AssignedReviewerId_Status] ON [Claims] ([AssignedReviewerId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Claims_DecidedById] ON [Claims] ([DecidedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Claims_PolicyId_ClaimReference] ON [Claims] ([PolicyId], [ClaimReference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Claims_Status_SubmittedAt] ON [Claims] ([Status], [SubmittedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClaimStatusHistories_ChangedById] ON [ClaimStatusHistories] ([ChangedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClaimStatusHistories_ClaimId_ChangedAt] ON [ClaimStatusHistories] ([ClaimId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ClaimSubmissions_ClaimId_AttemptNumber] ON [ClaimSubmissions] ([ClaimId], [AttemptNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ClaimSubmissions_Status_CreatedAt] ON [ClaimSubmissions] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Policies_PolicyholderId_Status] ON [Policies] ([PolicyholderId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Policies_PolicyNumber] ON [Policies] ([PolicyNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Policies_PolicyTypeId] ON [Policies] ([PolicyTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PolicyTypes_Name] ON [PolicyTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207103031_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207103031_InitialCreate', N'9.0.23');
END;

COMMIT;
GO

