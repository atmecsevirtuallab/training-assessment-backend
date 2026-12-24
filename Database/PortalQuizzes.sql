/*
   Quiz portal schema.
   Review and apply separately when the production database is ready.
   The API does not create these tables automatically.
*/
IF OBJECT_ID(N'dbo.PortalQuizzes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PortalQuizzes
    (
        QuizId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalQuizzes PRIMARY KEY,
        QuizKey NVARCHAR(12) NULL,
        Title NVARCHAR(200) NOT NULL,
        CreatedBy NVARCHAR(150) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PortalQuizzes_CreatedAt DEFAULT SYSUTCDATETIME(),
        TargetAudience NVARCHAR(200) NOT NULL,
        ScheduledStartAt DATETIME2(0) NULL,
        ScheduledEndAt DATETIME2(0) NULL,
        DurationMinutes INT NOT NULL CONSTRAINT DF_PortalQuizzes_DurationMinutes DEFAULT 30,
        QuestionsJson NVARCHAR(MAX) NOT NULL,
        MaximumScore INT NOT NULL,
        IsResultsPublished BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsResultsPublished DEFAULT 0,
        IsArchived BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsArchived DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PortalQuizzes_Status DEFAULT 'Draft'
    );
END;
GO

-- Draft quizzes have no schedule key or date window. Existing scheduled rows remain intact.
IF OBJECT_ID(N'dbo.UQ_PortalQuizzes_QuizKey', N'UQ') IS NOT NULL
    ALTER TABLE dbo.PortalQuizzes DROP CONSTRAINT UQ_PortalQuizzes_QuizKey;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PortalQuizzes') AND name=N'UX_PortalQuizzes_QuizKey')
    DROP INDEX UX_PortalQuizzes_QuizKey ON dbo.PortalQuizzes;
GO

ALTER TABLE dbo.PortalQuizzes ALTER COLUMN QuizKey NVARCHAR(12) NULL;
ALTER TABLE dbo.PortalQuizzes ALTER COLUMN ScheduledStartAt DATETIME2(0) NULL;
ALTER TABLE dbo.PortalQuizzes ALTER COLUMN ScheduledEndAt DATETIME2(0) NULL;
GO

CREATE UNIQUE NONCLUSTERED INDEX UX_PortalQuizzes_QuizKey
    ON dbo.PortalQuizzes(QuizKey) WHERE QuizKey IS NOT NULL;
GO

IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsArchived') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD IsArchived BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsArchived DEFAULT 0 WITH VALUES;
GO

IF COL_LENGTH(N'dbo.PortalQuizzes', N'DurationMinutes') IS NULL
BEGIN
    ALTER TABLE dbo.PortalQuizzes
        ADD DurationMinutes INT NOT NULL
            CONSTRAINT DF_PortalQuizzes_DurationMinutes DEFAULT 30 WITH VALUES;
END;
GO

IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsResultsPublished') IS NULL
BEGIN
    ALTER TABLE dbo.PortalQuizzes
        ADD IsResultsPublished BIT NOT NULL
            CONSTRAINT DF_PortalQuizzes_IsResultsPublished DEFAULT 0 WITH VALUES;
END;
GO

-- Supports reusable quizzes with separate scheduled instances.
-- These additive changes preserve all existing quiz and attempt data.
IF COL_LENGTH(N'dbo.PortalQuizzes', N'ParentQuizId') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD ParentQuizId INT NULL;
GO

-- Quiz-level edit/delete passwords are stored as salted PBKDF2 hashes. Existing rows remain unchanged.
IF COL_LENGTH(N'dbo.PortalQuizzes', N'ProtectionPasswordHash') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD ProtectionPasswordHash NVARCHAR(256) NULL;
GO

IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsScheduleArchived') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD IsScheduleArchived BIT NOT NULL
        CONSTRAINT DF_PortalQuizzes_IsScheduleArchived DEFAULT 0 WITH VALUES;
GO

IF OBJECT_ID(N'dbo.PortalQuizAttempts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PortalQuizAttempts
    (
        AttemptId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalQuizAttempts PRIMARY KEY,
        QuizId INT NOT NULL,
        Name NVARCHAR(150) NOT NULL,
        Usn NVARCHAR(30) NOT NULL,
        Semester NVARCHAR(30) NOT NULL,
        Section NVARCHAR(30) NOT NULL,
        Department NVARCHAR(200) NOT NULL CONSTRAINT DF_PortalQuizAttempts_Department DEFAULT '',
        StartedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PortalQuizAttempts_StartedAt DEFAULT SYSUTCDATETIME(),
        SubmittedAt DATETIME2(0) NULL,
        Score INT NULL,
        AnswersJson NVARCHAR(MAX) NULL,
        IsBlacklisted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_IsBlacklisted DEFAULT 0,
        CONSTRAINT FK_PortalQuizAttempts_Quiz FOREIGN KEY (QuizId) REFERENCES dbo.PortalQuizzes (QuizId),
        CONSTRAINT UQ_PortalQuizAttempts_QuizUsn UNIQUE (QuizId, Usn)
    );
END;
GO

IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'Department') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD Department NVARCHAR(200) NOT NULL CONSTRAINT DF_PortalQuizAttempts_Department DEFAULT '' WITH VALUES;
GO

IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'IsBlacklisted') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_IsBlacklisted DEFAULT 0 WITH VALUES;
GO

-- Keep all existing attempt rows while allowing a student to start a new reattempt row.
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.PortalQuizAttempts') AND name=N'UQ_PortalQuizAttempts_QuizUsn')
    ALTER TABLE dbo.PortalQuizAttempts DROP CONSTRAINT UQ_PortalQuizAttempts_QuizUsn;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PortalQuizAttempts') AND name=N'IX_PortalQuizAttempts_QuizUsnStartedAt')
    CREATE INDEX IX_PortalQuizAttempts_QuizUsnStartedAt ON dbo.PortalQuizAttempts(QuizId,Usn,StartedAt DESC,AttemptId DESC);
GO
