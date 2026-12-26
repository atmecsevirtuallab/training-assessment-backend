using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using TrainingAndAssessmentDataAccessLayer;
using TrainingAndAssessmentWebAPI.Models;
using TrainingAndAssessmentWebAPI.Services;
using TrainingAndAssessmentWebAPI.Hubs;

namespace TrainingAndAssessmentWebAPI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();
            builder.Services.AddSignalR();

            var connectionString = builder.Configuration.GetConnectionString("TrainingAssessmentPortal")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=TrainingAssessmentPortalDB;Trusted_Connection=True;TrustServerCertificate=True;";

            builder.Services.AddDbContext<TrainingAssessmentDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddDataProtection();
            builder.Services.AddScoped<PortalRepository>();
            builder.Services.AddScoped<QuizPortalService>();
            builder.Services.AddHostedService<QuizAttemptExpiryBackgroundService>();
            builder.Services.AddSingleton<QuizCoordinatorSessionStore>();
            builder.Services.AddScoped<EventPortalRepository>();
            builder.Services.AddScoped<EventReportWordService>();
            builder.Services.AddScoped<EventTeamWorkbookService>();
            builder.Services.AddScoped<ProgramExecutionService>();
            builder.Services.AddSingleton<InteractiveProgramService>();
            builder.Services.AddHttpClient<OllamaAnalysisService>(client => client.Timeout = TimeSpan.FromSeconds(90));
            builder.Services.AddSingleton<WordReportService>();
            builder.Services.AddSingleton<EmailOtpService>();
            builder.Services.AddScoped<DatabaseBackupService>();
            builder.Services.AddSingleton<LiveQuizCoordinator>();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("TrainingAssessmentPortal", policy =>
                    policy.SetIsOriginAllowed(origin =>
                    {
                        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
                        var localDevelopment = uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                            || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase);
                        return localDevelopment
                            || origin.Equals("https://atme-training-and-assessment.web.app", StringComparison.OrdinalIgnoreCase)
                            || origin.Equals("https://tap.cseatmeapps.in", StringComparison.OrdinalIgnoreCase)
                            || origin.EndsWith(".cseatmeapps.in", StringComparison.OrdinalIgnoreCase);
                    })
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
            });

            builder.Services.AddOpenApi();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Auto-create/ensure DB schema is ready on startup
            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<TrainingAssessmentDbContext>();
                    dbContext.Database.EnsureCreated();
                }
                catch (Exception ex)
                {
                    app.Logger.LogWarning(ex, "Database connection check notice: {Message}", ex.Message);
                }
            }

            try
            {
                using var quizSchemaConnection = new SqlConnection(connectionString);
                quizSchemaConnection.Open();
                using var quizSchemaCommand = new SqlCommand(@"
IF OBJECT_ID(N'dbo.PortalQuizzes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PortalQuizzes
    (
        QuizId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalQuizzes PRIMARY KEY,
        QuizKey NVARCHAR(12) NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        CreatedBy NVARCHAR(150) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PortalQuizzes_CreatedAt DEFAULT SYSUTCDATETIME(),
        TargetAudience NVARCHAR(200) NOT NULL,
        ScheduledStartAt DATETIME2(0) NOT NULL,
        ScheduledEndAt DATETIME2(0) NOT NULL,
        DurationMinutes INT NOT NULL CONSTRAINT DF_PortalQuizzes_DurationMinutes DEFAULT 30,
        QuestionsJson NVARCHAR(MAX) NOT NULL,
        MaximumScore INT NOT NULL,
        IsResultsPublished BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsResultsPublished DEFAULT 0,
        IsArchived BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsArchived DEFAULT 0,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PortalQuizzes_Status DEFAULT 'Scheduled',
        CONSTRAINT UQ_PortalQuizzes_QuizKey UNIQUE (QuizKey)
    );
END;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'DurationMinutes') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD DurationMinutes INT NOT NULL CONSTRAINT DF_PortalQuizzes_DurationMinutes DEFAULT 30 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsResultsPublished') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD IsResultsPublished BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsResultsPublished DEFAULT 0 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsArchived') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD IsArchived BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsArchived DEFAULT 0 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'ParentQuizId') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD ParentQuizId INT NULL;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'ProtectionPasswordHash') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD ProtectionPasswordHash NVARCHAR(256) NULL;
UPDATE q SET ParentQuizId = roots.RootQuizId
FROM dbo.PortalQuizzes q
CROSS APPLY (SELECT MIN(q2.QuizId) AS RootQuizId FROM dbo.PortalQuizzes q2 WHERE q2.Title=q.Title AND q2.CreatedBy=q.CreatedBy AND q2.TargetAudience=q.TargetAudience AND q2.QuestionsJson=q.QuestionsJson) roots
WHERE q.ParentQuizId IS NULL;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsScheduleArchived') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD IsScheduleArchived BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsScheduleArchived DEFAULT 0 WITH VALUES;
UPDATE dbo.PortalQuizzes SET IsScheduleArchived=IsArchived WHERE IsScheduleArchived=0 AND IsArchived=1;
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
        WasViolated BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_WasViolated DEFAULT 0,
        UserId NVARCHAR(20) NULL,
        HasStarted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_HasStarted DEFAULT 1,
        CONSTRAINT FK_PortalQuizAttempts_Quiz FOREIGN KEY (QuizId) REFERENCES dbo.PortalQuizzes (QuizId),
        CONSTRAINT UQ_PortalQuizAttempts_QuizUsn UNIQUE (QuizId, Usn)
    );
END;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'Department') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD Department NVARCHAR(200) NOT NULL CONSTRAINT DF_PortalQuizAttempts_Department DEFAULT '' WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'IsBlacklisted') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_IsBlacklisted DEFAULT 0 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'WasViolated') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD WasViolated BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_WasViolated DEFAULT 0 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'UserId') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD UserId NVARCHAR(20) NULL;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'HasStarted') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD HasStarted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_HasStarted DEFAULT 1 WITH VALUES;
IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.PortalQuizAttempts') AND name=N'UQ_PortalQuizAttempts_QuizUsn')
    ALTER TABLE dbo.PortalQuizAttempts DROP CONSTRAINT UQ_PortalQuizAttempts_QuizUsn;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PortalQuizAttempts') AND name=N'IX_PortalQuizAttempts_QuizUsnStartedAt')
    CREATE INDEX IX_PortalQuizAttempts_QuizUsnStartedAt ON dbo.PortalQuizAttempts(QuizId,Usn,StartedAt DESC,AttemptId DESC);
", quizSchemaConnection);
                quizSchemaCommand.ExecuteNonQuery();
                using (var liveUserIdBackfill = new SqlCommand(@";WITH MissingUserIds AS
(
    SELECT AttemptId,QuizId,ROW_NUMBER() OVER(PARTITION BY QuizId ORDER BY StartedAt,AttemptId) AS SequenceNumber
    FROM dbo.PortalQuizAttempts WHERE UserId IS NULL
)
UPDATE attempt
SET UserId=CONCAT(N'UId',CONVERT(NVARCHAR(15),COALESCE((SELECT MAX(TRY_CONVERT(BIGINT,SUBSTRING(existing.UserId,4,16)))
    FROM dbo.PortalQuizAttempts existing WHERE existing.QuizId=missing.QuizId AND existing.UserId IS NOT NULL),0)+missing.SequenceNumber))
FROM dbo.PortalQuizAttempts attempt INNER JOIN MissingUserIds missing ON missing.AttemptId=attempt.AttemptId;", quizSchemaConnection))
                    liveUserIdBackfill.ExecuteNonQuery();
                using (var liveUserIdIndex = new SqlCommand(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PortalQuizAttempts') AND name=N'UX_PortalQuizAttempts_QuizUserId')
    CREATE UNIQUE INDEX UX_PortalQuizAttempts_QuizUserId ON dbo.PortalQuizAttempts(QuizId,UserId);", quizSchemaConnection))
                    liveUserIdIndex.ExecuteNonQuery();

                var seedPath = Path.Combine(AppContext.BaseDirectory, "Data", "FirstQuizSeed.json");
                if (File.Exists(seedPath))
                {
                    var seedQuestions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(File.ReadAllText(seedPath),
                        new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
                    if (seedQuestions.Count == 50)
                    {
                        using var transaction = quizSchemaConnection.BeginTransaction(IsolationLevel.Serializable);
                        using var existingSeed = new SqlCommand("SELECT COUNT(1) FROM dbo.PortalQuizzes WITH (UPDLOCK,HOLDLOCK) WHERE Title=@title AND TargetAudience=@audience", quizSchemaConnection, transaction);
                        existingSeed.Parameters.Add(new SqlParameter("@title", System.Data.SqlDbType.NVarChar, 200) { Value = "OOP with Java - 1BCS302" });
                        existingSeed.Parameters.Add(new SqlParameter("@audience", System.Data.SqlDbType.NVarChar, 200) { Value = "3rd CSE Students" });
                        if (Convert.ToInt32(existingSeed.ExecuteScalar()) == 0)
                        {
                            string seedKey;
                            do
                            {
                                seedKey = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
                                using var keyCheck = new SqlCommand("SELECT COUNT(1) FROM dbo.PortalQuizzes WHERE QuizKey=@key", quizSchemaConnection, transaction);
                                keyCheck.Parameters.Add(new SqlParameter("@key", System.Data.SqlDbType.NVarChar, 12) { Value = seedKey });
                                if (Convert.ToInt32(keyCheck.ExecuteScalar()) == 0) break;
                            } while (true);

                            using var insertSeed = new SqlCommand(@"INSERT INTO dbo.PortalQuizzes
(QuizKey,Title,CreatedBy,TargetAudience,ScheduledStartAt,ScheduledEndAt,DurationMinutes,QuestionsJson,MaximumScore,Status)
VALUES(@key,@title,@createdBy,@audience,@starts,@ends,60,@questions,50,'Scheduled');", quizSchemaConnection, transaction);
                            insertSeed.Parameters.Add(new SqlParameter("@key", System.Data.SqlDbType.NVarChar, 12) { Value = seedKey });
                            insertSeed.Parameters.Add(new SqlParameter("@title", System.Data.SqlDbType.NVarChar, 200) { Value = "OOP with Java - 1BCS302" });
                            insertSeed.Parameters.Add(new SqlParameter("@createdBy", System.Data.SqlDbType.NVarChar, 150) { Value = "Theja N - CSE" });
                            insertSeed.Parameters.Add(new SqlParameter("@audience", System.Data.SqlDbType.NVarChar, 200) { Value = "3rd CSE Students" });
                            insertSeed.Parameters.Add(new SqlParameter("@starts", System.Data.SqlDbType.DateTime2) { Value = new DateTime(2026, 12, 28, 5, 30, 0, DateTimeKind.Utc) });
                            insertSeed.Parameters.Add(new SqlParameter("@ends", System.Data.SqlDbType.DateTime2) { Value = new DateTime(2026, 12, 28, 11, 30, 0, DateTimeKind.Utc) });
                            insertSeed.Parameters.Add(new SqlParameter("@questions", System.Data.SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(seedQuestions, new JsonSerializerOptions(JsonSerializerDefaults.Web)) });
                            insertSeed.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    else
                    {
                        app.Logger.LogWarning("OOP Java quiz seed was skipped because the question bank did not contain exactly 50 questions.");
                    }
                }
                using (var parentBackfill = new SqlCommand("UPDATE dbo.PortalQuizzes SET ParentQuizId=QuizId WHERE ParentQuizId IS NULL", quizSchemaConnection))
                    parentBackfill.ExecuteNonQuery();
                using (var creatorUpdate = new SqlCommand("UPDATE dbo.PortalQuizzes SET CreatedBy=N'Theja N - CSE' WHERE Title=N'OOP with Java - 1BCS302' AND TargetAudience=N'3rd CSE Students' AND CreatedBy=N'Quiz Coordinator'", quizSchemaConnection))
                    creatorUpdate.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Quiz portal database schema initialization failed. Existing data was not changed.");
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.MapOpenApi();
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Angular development runs on HTTP (localhost:4200) and calls the HTTP API.
            // Redirecting an OPTIONS preflight to HTTPS causes browsers to reject PUT/POST requests.
            if (!app.Environment.IsDevelopment())
            {
                app.UseHttpsRedirection();
            }
            app.UseCors("TrainingAssessmentPortal");
            app.UseAuthorization();
            app.MapControllers();
            app.MapHub<LiveQuizHub>("/hubs/live-quiz");

            app.Run();
        }
    }
}
