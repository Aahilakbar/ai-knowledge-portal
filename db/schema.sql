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
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Audit] (
        [Id] bigint NOT NULL IDENTITY,
        [At] datetime2 NOT NULL,
        [ActorId] int NULL,
        [Actor] nvarchar(160) NOT NULL,
        [Action] nvarchar(80) NOT NULL,
        [EntityType] nvarchar(40) NULL,
        [EntityId] int NULL,
        [Detail] nvarchar(600) NULL,
        CONSTRAINT [PK_Audit] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Events] (
        [Id] bigint NOT NULL IDENTITY,
        [At] datetime2 NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [ResourceId] int NULL,
        [Registered] bit NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Feedback] (
        [Id] int NOT NULL IDENTITY,
        [ResourceId] int NOT NULL,
        [Rating] int NOT NULL,
        [Comment] nvarchar(500) NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_Feedback] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [LearningPaths] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Level] nvarchar(5) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_LearningPaths] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [LoginCodes] (
        [Id] int NOT NULL IDENTITY,
        [Email] nvarchar(254) NOT NULL,
        [CodeHash] nvarchar(64) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [Attempts] int NOT NULL,
        [Used] bit NOT NULL,
        [Name] nvarchar(120) NULL,
        [Country] nvarchar(80) NULL,
        [Consent] bit NOT NULL,
        CONSTRAINT [PK_LoginCodes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Quizzes] (
        [Id] int NOT NULL IDENTITY,
        [FamilyId] int NULL,
        [Purpose] nvarchar(20) NOT NULL,
        [Published] bit NOT NULL,
        [TranscriptStatus] nvarchar(10) NULL,
        [VisualFlag] bit NOT NULL,
        [Version] nvarchar(40) NULL,
        CONSTRAINT [PK_Quizzes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Requests] (
        [Id] int NOT NULL IDENTITY,
        [Organisation] nvarchar(200) NOT NULL,
        [Purpose] nvarchar(2000) NOT NULL,
        [ReplyEmail] nvarchar(254) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [NoticeVersion] nvarchar(40) NOT NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Resources] (
        [Id] int NOT NULL IDENTITY,
        [FamilyId] int NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [Summary] nvarchar(2000) NOT NULL,
        [Body] nvarchar(max) NULL,
        [Url] nvarchar(1000) NULL,
        [FileName] nvarchar(200) NULL,
        [Format] nvarchar(40) NOT NULL,
        [Topic] nvarchar(80) NOT NULL,
        [Category] nvarchar(40) NULL,
        [Level] nvarchar(5) NOT NULL,
        [Language] nvarchar(5) NOT NULL,
        [DurationText] nvarchar(120) NULL,
        [DurationBucket] nvarchar(10) NULL,
        [CostType] nvarchar(10) NULL,
        [CostText] nvarchar(120) NULL,
        [Credential] nvarchar(120) NULL,
        [Prerequisites] nvarchar(200) NULL,
        [StatedAudience] nvarchar(200) NULL,
        [CoversPrivacy] bit NULL,
        [EthicsCoverage] nvarchar(20) NULL,
        [SourceOrg] nvarchar(200) NOT NULL,
        [Audiences] nvarchar(max) NOT NULL,
        [Tags] nvarchar(max) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [IsFeatured] bit NOT NULL,
        [IsInstitutional] bit NOT NULL,
        [Board] nvarchar(80) NULL,
        [Owner] nvarchar(120) NULL,
        [Note] nvarchar(400) NULL,
        [PossibleDuplicate] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewDueAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Resources] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Settings] (
        [Key] nvarchar(40) NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [Email] nvarchar(254) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [Country] nvarchar(80) NULL,
        [AgeGroup] nvarchar(20) NULL,
        [Background] nvarchar(120) NULL,
        [Language] nvarchar(5) NOT NULL,
        [SelfLevel] nvarchar(5) NULL,
        [Segments] nvarchar(max) NOT NULL,
        [Interests] nvarchar(max) NOT NULL,
        [OutreachConsent] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [DeletionRequestedAt] datetime2 NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Questions] (
        [Id] int NOT NULL IDENTITY,
        [QuizId] int NOT NULL,
        [Type] nvarchar(10) NOT NULL,
        [Domain] nvarchar(5) NULL,
        [Position] int NOT NULL,
        [CorrectIndex] int NULL,
        [SourceRef] nvarchar(200) NULL,
        [WeakEvidence] bit NOT NULL,
        [Verified] bit NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [Generator] nvarchar(120) NOT NULL,
        [GeneratedAt] datetime2 NOT NULL,
        [GeneratedBy] nvarchar(120) NOT NULL,
        [EditedBy] nvarchar(120) NULL,
        [ApprovedBy] nvarchar(120) NULL,
        [ApprovedAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Questions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Questions_Quizzes_QuizId] FOREIGN KEY ([QuizId]) REFERENCES [Quizzes] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [LearningPathItems] (
        [Id] int NOT NULL IDENTITY,
        [LearningPathId] int NOT NULL,
        [ResourceId] int NOT NULL,
        [Position] int NOT NULL,
        CONSTRAINT [PK_LearningPathItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LearningPathItems_LearningPaths_LearningPathId] FOREIGN KEY ([LearningPathId]) REFERENCES [LearningPaths] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_LearningPathItems_Resources_ResourceId] FOREIGN KEY ([ResourceId]) REFERENCES [Resources] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [Attempts] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [QuizId] int NOT NULL,
        [Purpose] nvarchar(20) NOT NULL,
        [ResourceId] int NULL,
        [Score] int NOT NULL,
        [Total] int NOT NULL,
        [Percent] int NOT NULL,
        [Band] nvarchar(5) NULL,
        [DomainJson] nvarchar(200) NULL,
        [Language] nvarchar(5) NOT NULL,
        [Version] nvarchar(40) NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_Attempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Attempts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [ConsentRecords] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Granted] bit NOT NULL,
        [NoticeVersion] nvarchar(40) NOT NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_ConsentRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ConsentRecords_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [ProgressRecords] (
        [UserId] int NOT NULL,
        [ResourceId] int NOT NULL,
        [Status] nvarchar(5) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ProgressRecords] PRIMARY KEY ([UserId], [ResourceId]),
        CONSTRAINT [FK_ProgressRecords_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [SavedResources] (
        [UserId] int NOT NULL,
        [ResourceId] int NOT NULL,
        [At] datetime2 NOT NULL,
        CONSTRAINT [PK_SavedResources] PRIMARY KEY ([UserId], [ResourceId]),
        CONSTRAINT [FK_SavedResources_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE TABLE [QuestionTexts] (
        [Id] int NOT NULL IDENTITY,
        [QuestionId] int NOT NULL,
        [Language] nvarchar(5) NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        [Options] nvarchar(max) NOT NULL,
        [Explanation] nvarchar(max) NOT NULL,
        [Reviewed] bit NOT NULL,
        CONSTRAINT [PK_QuestionTexts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_QuestionTexts_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Attempts_UserId_Purpose_At] ON [Attempts] ([UserId], [Purpose], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Audit_At] ON [Audit] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Audit_EntityType_EntityId] ON [Audit] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_ConsentRecords_UserId] ON [ConsentRecords] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Events_At_Type] ON [Events] ([At], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Feedback_ResourceId_At] ON [Feedback] ([ResourceId], [At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_LearningPathItems_LearningPathId_Position] ON [LearningPathItems] ([LearningPathId], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_LearningPathItems_ResourceId] ON [LearningPathItems] ([ResourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_LoginCodes_Email_ExpiresAt] ON [LoginCodes] ([Email], [ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Questions_QuizId] ON [Questions] ([QuizId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_QuestionTexts_QuestionId_Language] ON [QuestionTexts] ([QuestionId], [Language]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Quizzes_Purpose_FamilyId] ON [Quizzes] ([Purpose], [FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Requests_At] ON [Requests] ([At]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Resources_FamilyId] ON [Resources] ([FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Resources_ReviewDueAt] ON [Resources] ([ReviewDueAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Resources_Status_IsFeatured] ON [Resources] ([Status], [IsFeatured]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Resources_Status_Language_Level] ON [Resources] ([Status], [Language], [Level]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Resources_Status_Topic] ON [Resources] ([Status], [Topic]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Resources_Url] ON [Resources] ([Url]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_Users_Role] ON [Users] ([Role]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121133635_InitialSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121133635_InitialSchema', N'9.0.6');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121140359_ResourceThumbnail'
)
BEGIN
    ALTER TABLE [Resources] ADD [ImageFile] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121140359_ResourceThumbnail'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121140359_ResourceThumbnail', N'9.0.6');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121142059_ResourcePreviewImage'
)
BEGIN
    ALTER TABLE [Resources] ADD [ImageUrl] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121142059_ResourcePreviewImage'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121142059_ResourcePreviewImage', N'9.0.6');
END;

COMMIT;
GO

