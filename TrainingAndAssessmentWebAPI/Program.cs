using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using TrainingAndAssessmentDataAccessLayer;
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
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PortalQuizzes_Status DEFAULT 'Scheduled',
        CONSTRAINT UQ_PortalQuizzes_QuizKey UNIQUE (QuizKey)
    );
END;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'DurationMinutes') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD DurationMinutes INT NOT NULL CONSTRAINT DF_PortalQuizzes_DurationMinutes DEFAULT 30 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizzes', N'IsResultsPublished') IS NULL
    ALTER TABLE dbo.PortalQuizzes ADD IsResultsPublished BIT NOT NULL CONSTRAINT DF_PortalQuizzes_IsResultsPublished DEFAULT 0 WITH VALUES;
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
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'Department') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD Department NVARCHAR(200) NOT NULL CONSTRAINT DF_PortalQuizAttempts_Department DEFAULT '' WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'IsBlacklisted') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD IsBlacklisted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_IsBlacklisted DEFAULT 0 WITH VALUES;", quizSchemaConnection);
                quizSchemaCommand.ExecuteNonQuery();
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
