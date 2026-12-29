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
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    IF SCHEMA_ID(N'quran') IS NULL EXEC(N'CREATE SCHEMA [quran];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    IF SCHEMA_ID(N'reading') IS NULL EXEC(N'CREATE SCHEMA [reading];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    IF SCHEMA_ID(N'identity') IS NULL EXEC(N'CREATE SCHEMA [identity];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [quran].[ImportRecords] (
        [Id] uniqueidentifier NOT NULL,
        [Source] nvarchar(200) NOT NULL,
        [Version] nvarchar(50) NOT NULL,
        [Checksum] nvarchar(64) NOT NULL,
        [SurahCount] int NOT NULL,
        [VerseCount] int NOT NULL,
        [ImportedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ImportRecords] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [reading].[ReadingPlans] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [FromSurah] smallint NOT NULL,
        [FromVerse] smallint NOT NULL,
        [ToSurah] smallint NOT NULL,
        [ToVerse] smallint NOT NULL,
        [Goal_Frequency] int NOT NULL,
        [Goal_Deadline] date NULL,
        [Progress_CurrentPosition_Surah] smallint NULL,
        [Progress_CurrentPosition_Verse] smallint NULL,
        [Progress_PercentageComplete] float NOT NULL,
        [StartDate] date NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_ReadingPlans] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [reading].[ReadingSessions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [ReadingPlanId] uniqueidentifier NULL,
        [Status] int NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        [LastPosition_Surah] smallint NULL,
        [LastPosition_Verse] smallint NULL,
        CONSTRAINT [PK_ReadingSessions] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [quran].[Surahs] (
        [Number] smallint NOT NULL,
        [ArabicName] nvarchar(64) NOT NULL,
        [TransliteratedName] nvarchar(64) NOT NULL,
        [EnglishMeaning] nvarchar(128) NOT NULL,
        [RevelationType] nvarchar(16) NOT NULL,
        [OrderOfRevelation] smallint NULL,
        CONSTRAINT [PK_Surahs] PRIMARY KEY ([Number])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [identity].[Users] (
        [Id] uniqueidentifier NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [TimeZone] nvarchar(64) NOT NULL,
        [PreferredLanguage] nvarchar(16) NOT NULL,
        [Theme] nvarchar(16) NOT NULL,
        [NotificationsEnabled] bit NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [quran].[Verses] (
        [Id] int NOT NULL,
        [ArabicText] nvarchar(max) NOT NULL,
        [Juz] smallint NOT NULL,
        [Hizb] smallint NOT NULL,
        [Page] smallint NOT NULL,
        [Ruku] smallint NOT NULL,
        [SurahNumber] smallint NOT NULL,
        CONSTRAINT [PK_Verses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Verses_Surahs_SurahNumber] FOREIGN KEY ([SurahNumber]) REFERENCES [quran].[Surahs] ([Number]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE TABLE [identity].[UserProfiles] (
        [UserId] uniqueidentifier NOT NULL,
        [DisplayName] nvarchar(50) NOT NULL,
        [Bio] nvarchar(max) NULL,
        [AvatarUrl] nvarchar(2048) NULL,
        CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_UserProfiles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [identity].[Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReadingPlans_UserId] ON [reading].[ReadingPlans] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReadingSessions_ReadingPlanId] ON [reading].[ReadingSessions] ([ReadingPlanId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReadingSessions_UserId] ON [reading].[ReadingSessions] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [identity].[Users] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Verses_SurahNumber] ON [quran].[Verses] ([SurahNumber]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213070543_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213070543_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    ALTER TABLE [identity].[Users] ADD [DeletionRequestedAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    ALTER TABLE [identity].[Users] ADD [ScheduledDeletionAtUtc] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    CREATE TABLE [identity].[DataExports] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        [ExpiresAtUtc] datetime2 NULL,
        [Package] varbinary(max) NULL,
        CONSTRAINT [PK_DataExports] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    CREATE INDEX [IX_Users_ScheduledDeletionAtUtc] ON [identity].[Users] ([ScheduledDeletionAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    CREATE INDEX [IX_DataExports_ExpiresAtUtc] ON [identity].[DataExports] ([ExpiresAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_DataExports_OnePending] ON [identity].[DataExports] ([UserId]) WHERE [Status] = 0');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    CREATE INDEX [IX_DataExports_UserId] ON [identity].[DataExports] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213072852_AddAccountDeletionAndDataExport'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213072852_AddAccountDeletionAndDataExport', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    IF SCHEMA_ID(N'study') IS NULL EXEC(N'CREATE SCHEMA [study];');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE TABLE [study].[Collections] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [IsDefault] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Collections] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE TABLE [study].[Highlights] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Surah] smallint NOT NULL,
        [Verse] smallint NOT NULL,
        [StartOffset] int NOT NULL,
        [EndOffset] int NOT NULL,
        [Color] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Highlights] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE TABLE [study].[Notes] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Surah] smallint NOT NULL,
        [Verse] smallint NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [IsDeleted] bit NOT NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Notes] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE TABLE [study].[Bookmarks] (
        [Id] uniqueidentifier NOT NULL,
        [VerseKey] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CollectionId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Bookmarks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Bookmarks_Collections_CollectionId] FOREIGN KEY ([CollectionId]) REFERENCES [study].[Collections] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Bookmarks_CollectionVerse] ON [study].[Bookmarks] ([CollectionId], [VerseKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Collections_OneDefault] ON [study].[Collections] ([UserId]) WHERE [IsDefault] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE INDEX [IX_Collections_UserId] ON [study].[Collections] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE INDEX [IX_Highlights_UserId] ON [study].[Highlights] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    CREATE INDEX [IX_Notes_UserId] ON [study].[Notes] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140157_AddPersonalStudy'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214140157_AddPersonalStudy', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220174242_AddTranslations'
)
BEGIN
    CREATE TABLE [quran].[Translations] (
        [Id] uniqueidentifier NOT NULL,
        [Language] nvarchar(5) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Publisher] nvarchar(200) NOT NULL,
        [SourceName] nvarchar(200) NOT NULL,
        [SourceUrl] nvarchar(200) NOT NULL,
        [Version] nvarchar(200) NOT NULL,
        [VerseCount] int NOT NULL,
        [Status] int NOT NULL,
        [SubmittedBy] uniqueidentifier NOT NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [ReviewedBy] uniqueidentifier NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewNotes] nvarchar(2000) NULL,
        [PublishedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Translations] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220174242_AddTranslations'
)
BEGIN
    CREATE TABLE [quran].[TranslationVerses] (
        [TranslationId] uniqueidentifier NOT NULL,
        [Surah] smallint NOT NULL,
        [Verse] smallint NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        [Footnotes] nvarchar(max) NULL,
        CONSTRAINT [PK_TranslationVerses] PRIMARY KEY ([TranslationId], [Surah], [Verse]),
        CONSTRAINT [FK_TranslationVerses_Translations_TranslationId] FOREIGN KEY ([TranslationId]) REFERENCES [quran].[Translations] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220174242_AddTranslations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Translations_Source] ON [quran].[Translations] ([Language], [SourceName], [Version]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220174242_AddTranslations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220174242_AddTranslations', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220180127_AddTafsirs'
)
BEGIN
    CREATE TABLE [quran].[Tafsirs] (
        [Id] uniqueidentifier NOT NULL,
        [Language] nvarchar(5) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Author] nvarchar(200) NOT NULL,
        [SourceName] nvarchar(200) NOT NULL,
        [SourceUrl] nvarchar(200) NOT NULL,
        [Version] nvarchar(200) NOT NULL,
        [EntryCount] int NOT NULL,
        [Status] int NOT NULL,
        [SubmittedBy] uniqueidentifier NOT NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [ReviewedBy] uniqueidentifier NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewNotes] nvarchar(2000) NULL,
        [PublishedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Tafsirs] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220180127_AddTafsirs'
)
BEGIN
    CREATE TABLE [quran].[TafsirVerses] (
        [TafsirId] uniqueidentifier NOT NULL,
        [Surah] smallint NOT NULL,
        [Verse] smallint NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_TafsirVerses] PRIMARY KEY ([TafsirId], [Surah], [Verse]),
        CONSTRAINT [FK_TafsirVerses_Tafsirs_TafsirId] FOREIGN KEY ([TafsirId]) REFERENCES [quran].[Tafsirs] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220180127_AddTafsirs'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tafsirs_Source] ON [quran].[Tafsirs] ([Language], [SourceName], [Version]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261220180127_AddTafsirs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261220180127_AddTafsirs', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221080146_AddContentRevisions'
)
BEGIN
    CREATE TABLE [quran].[ContentRevisions] (
        [Id] uniqueidentifier NOT NULL,
        [Kind] int NOT NULL,
        [TargetId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(2000) NOT NULL,
        [ChangeCount] int NOT NULL,
        [Status] int NOT NULL,
        [SubmittedBy] uniqueidentifier NOT NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [ReviewedBy] uniqueidentifier NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewNotes] nvarchar(2000) NULL,
        [AppliedAtUtc] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_ContentRevisions] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221080146_AddContentRevisions'
)
BEGIN
    CREATE TABLE [quran].[ContentRevisionChanges] (
        [RevisionId] uniqueidentifier NOT NULL,
        [Surah] smallint NOT NULL,
        [Verse] smallint NOT NULL,
        [OldText] nvarchar(max) NULL,
        [NewText] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_ContentRevisionChanges] PRIMARY KEY ([RevisionId], [Surah], [Verse]),
        CONSTRAINT [FK_ContentRevisionChanges_ContentRevisions_RevisionId] FOREIGN KEY ([RevisionId]) REFERENCES [quran].[ContentRevisions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221080146_AddContentRevisions'
)
BEGIN
    CREATE INDEX [IX_ContentRevisions_Kind_TargetId] ON [quran].[ContentRevisions] ([Kind], [TargetId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221080146_AddContentRevisions'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ContentRevisions_OneActive] ON [quran].[ContentRevisions] ([Kind], [TargetId]) WHERE [Status] IN (1, 2)');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221080146_AddContentRevisions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221080146_AddContentRevisions', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221191701_AddSearchIndex'
)
BEGIN
    CREATE TABLE [quran].[SearchDocuments] (
        [Id] int NOT NULL IDENTITY,
        [Kind] int NOT NULL,
        [SourceId] uniqueidentifier NOT NULL,
        [SourceName] nvarchar(200) NULL,
        [Surah] smallint NOT NULL,
        [Verse] smallint NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        [NormalizedText] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_SearchDocuments] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221191701_AddSearchIndex'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SearchDocuments_Kind_SourceId_Surah_Verse] ON [quran].[SearchDocuments] ([Kind], [SourceId], [Surah], [Verse]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221191701_AddSearchIndex'
)
BEGIN
    CREATE INDEX [IX_SearchDocuments_Surah_Verse] ON [quran].[SearchDocuments] ([Surah], [Verse]);
END;
GO

COMMIT;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221191701_AddSearchIndex'
)
BEGIN
    IF FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'MahyarSearch')
            EXEC(N'CREATE FULLTEXT CATALOG [MahyarSearch]');
        IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'[quran].[SearchDocuments]'))
            EXEC(N'CREATE FULLTEXT INDEX ON [quran].[SearchDocuments] ([NormalizedText] LANGUAGE 0) KEY INDEX [PK_SearchDocuments] ON [MahyarSearch] WITH CHANGE_TRACKING AUTO, STOPLIST = OFF');
    END
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261221191701_AddSearchIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261221191701_AddSearchIndex', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    CREATE TABLE [study].[Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(50) NOT NULL,
        [Message] nvarchar(200) NULL,
        [ReminderId] uniqueidentifier NULL,
        [ReadingPlanId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ReadAtUtc] datetime2 NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    CREATE TABLE [study].[Reminders] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TimeOfDay] time NOT NULL,
        [TimeZone] nvarchar(100) NOT NULL,
        [Days] tinyint NOT NULL,
        [ReadingPlanId] uniqueidentifier NULL,
        [Message] nvarchar(200) NULL,
        [IsEnabled] bit NOT NULL,
        [NextDueUtc] datetime2 NULL,
        [LastDeliveredAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Reminders] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    CREATE INDEX [IX_Notifications_CreatedAt] ON [study].[Notifications] ([CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    CREATE INDEX [IX_Notifications_User] ON [study].[Notifications] ([UserId], [CreatedAtUtc]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Reminders_NextDue] ON [study].[Reminders] ([NextDueUtc]) WHERE [IsEnabled] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    CREATE INDEX [IX_Reminders_UserId] ON [study].[Reminders] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227081401_AddReminders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261227081401_AddReminders', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227082751_AddRecitations'
)
BEGIN
    CREATE TABLE [quran].[Recitations] (
        [Id] uniqueidentifier NOT NULL,
        [ReciterName] nvarchar(100) NOT NULL,
        [UrlTemplate] nvarchar(500) NOT NULL,
        [SourceName] nvarchar(100) NOT NULL,
        [SourceUrl] nvarchar(500) NOT NULL,
        [LicenceNote] nvarchar(1000) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_Recitations] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227082751_AddRecitations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Recitations_Source] ON [quran].[Recitations] ([ReciterName], [SourceName]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261227082751_AddRecitations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261227082751_AddRecitations', N'8.0.11');
END;
GO

COMMIT;
GO

