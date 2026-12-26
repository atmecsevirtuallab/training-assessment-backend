using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using TrainingAndAssessmentWebAPI.Models;

namespace TrainingAndAssessmentWebAPI.Services;

public sealed class QuizPortalService(IConfiguration configuration, QuizCoordinatorSessionStore coordinatorSessions)
{
    private static readonly SemaphoreSlim LiveSchemaGate = new(1, 1);
    private static int _liveSchemaEnsured;
    private readonly string _connectionString = configuration.GetConnectionString("TrainingAssessmentPortal")
        ?? throw new InvalidOperationException("ConnectionStrings:TrainingAssessmentPortal is not configured.");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<PortalQuizListItemDto> CreateAsync(CreatePortalQuizDto dto)
    {
        Validate(dto);
        var protectionPasswordHash = HashProtectionPassword(dto.ProtectionPassword);
        var authenticatedFaculty = await RequireFacultyAsync(dto.CreatedByAccountId, dto.LoginHistoryId);
        var createdBy = string.IsNullOrWhiteSpace(dto.CreatedByName) ? authenticatedFaculty : dto.CreatedByName.Trim();
        if (createdBy.Length > 150) throw new ArgumentException("Creator name must be 150 characters or fewer.");
        var key = string.IsNullOrWhiteSpace(dto.QuizKey) ? await GenerateKeyAsync() : await ValidateRequestedKeyAsync(dto.QuizKey);
        var maxScore = dto.Questions.Sum(question => question.Marks);
        const string sql = @"INSERT INTO dbo.PortalQuizzes(QuizKey,Title,CreatedBy,TargetAudience,ScheduledStartAt,ScheduledEndAt,DurationMinutes,QuestionsJson,MaximumScore,Status,ProtectionPasswordHash)
VALUES(@key,@title,@createdBy,@audience,@startAt,@endAt,@duration,@questions,@maximumScore,'Scheduled',@protectionPasswordHash);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar, 12) { Value = key });
        command.Parameters.Add(new SqlParameter("@title", SqlDbType.NVarChar, 200) { Value = dto.Title.Trim() });
        command.Parameters.Add(new SqlParameter("@createdBy", SqlDbType.NVarChar, 150) { Value = createdBy });
        command.Parameters.Add(new SqlParameter("@audience", SqlDbType.NVarChar, 200) { Value = dto.TargetAudience.Trim() });
        command.Parameters.Add(new SqlParameter("@startAt", SqlDbType.DateTime2) { Value = dto.ScheduledStartAt.ToUniversalTime() });
        command.Parameters.Add(new SqlParameter("@endAt", SqlDbType.DateTime2) { Value = dto.ScheduledEndAt.ToUniversalTime() });
        command.Parameters.Add(new SqlParameter("@duration", SqlDbType.Int) { Value = dto.DurationMinutes });
        command.Parameters.Add(new SqlParameter("@questions", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(dto.Questions, JsonOptions) });
        command.Parameters.Add(new SqlParameter("@maximumScore", SqlDbType.Int) { Value = maxScore });
        command.Parameters.Add(new SqlParameter("@protectionPasswordHash", SqlDbType.NVarChar, 256) { Value = protectionPasswordHash });
        var id = Convert.ToInt32(await command.ExecuteScalarAsync());
        await using (var parentCommand = new SqlCommand("UPDATE dbo.PortalQuizzes SET ParentQuizId=@id WHERE QuizId=@id", connection))
        {
            parentCommand.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = id });
            await parentCommand.ExecuteNonQueryAsync();
        }
        return (await GetListAsync(dto.CreatedByAccountId, dto.LoginHistoryId, id)).Single();
    }

    public async Task<PortalQuizListItemDto> CreateDraftAsync(CreatePortalQuizDraftDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.CreatedByAccountId) ||
            dto.LoginHistoryId <= 0 || string.IsNullOrWhiteSpace(dto.TargetAudience))
            throw new ArgumentException("Quiz title, faculty session, and target audience are required.");
        if (dto.DurationMinutes is < 1 or > 300) throw new ArgumentException("Quiz duration must be between 1 and 300 minutes.");
        if (dto.Questions is null) throw new ArgumentException("Questions cannot be null.");
        if (dto.Questions.Count > 0) ValidateQuestions(dto.Questions);
        var protectionPasswordHash = HashProtectionPassword(dto.ProtectionPassword);
        var authenticatedFaculty = await RequireFacultyAsync(dto.CreatedByAccountId, dto.LoginHistoryId);
        var createdBy = string.IsNullOrWhiteSpace(dto.CreatedByName) ? authenticatedFaculty : dto.CreatedByName.Trim();
        if (createdBy.Length > 150) throw new ArgumentException("Creator name must be 150 characters or fewer.");

        const string sql = @"INSERT INTO dbo.PortalQuizzes(QuizKey,Title,CreatedBy,TargetAudience,ScheduledStartAt,ScheduledEndAt,DurationMinutes,QuestionsJson,MaximumScore,Status,ProtectionPasswordHash)
VALUES(NULL,@title,@createdBy,@audience,NULL,NULL,@duration,@questions,@maximumScore,'Draft',@protectionPasswordHash);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@title", SqlDbType.NVarChar, 200) { Value = dto.Title.Trim() });
        command.Parameters.Add(new SqlParameter("@createdBy", SqlDbType.NVarChar, 150) { Value = createdBy });
        command.Parameters.Add(new SqlParameter("@audience", SqlDbType.NVarChar, 200) { Value = dto.TargetAudience.Trim() });
        command.Parameters.Add(new SqlParameter("@duration", SqlDbType.Int) { Value = dto.DurationMinutes });
        command.Parameters.Add(new SqlParameter("@questions", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(dto.Questions, JsonOptions) });
        command.Parameters.Add(new SqlParameter("@maximumScore", SqlDbType.Int) { Value = dto.Questions.Sum(question => question.Marks) });
        command.Parameters.Add(new SqlParameter("@protectionPasswordHash", SqlDbType.NVarChar, 256) { Value = protectionPasswordHash });
        var id = Convert.ToInt32(await command.ExecuteScalarAsync());
        await using (var parentCommand = new SqlCommand("UPDATE dbo.PortalQuizzes SET ParentQuizId=@id WHERE QuizId=@id", connection))
        {
            parentCommand.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = id });
            await parentCommand.ExecuteNonQueryAsync();
        }
        return (await GetListAsync(dto.CreatedByAccountId, dto.LoginHistoryId, id)).Single();
    }

    public async Task<PortalQuizListItemDto> ScheduleAgainAsync(int quizId, string accountId, long loginHistoryId, SchedulePortalQuizDto schedule)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        if (schedule.ScheduledEndAt <= schedule.ScheduledStartAt) throw new ArgumentException("The end time must be after the start time.");
        if (schedule.DurationMinutes is < 1 or > 300) throw new ArgumentException("Quiz duration must be between 1 and 300 minutes.");
        var key = string.IsNullOrWhiteSpace(schedule.QuizKey)
            ? await GenerateKeyAsync()
            : await ValidateRequestedKeyAsync(schedule.QuizKey);
        string title; string audience; string questionsJson; string creator; int maximumScore;
        await using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync();
            await using var command = new SqlCommand("SELECT TOP (1) Title,TargetAudience,QuestionsJson,MaximumScore,CreatedBy FROM dbo.PortalQuizzes WHERE COALESCE(ParentQuizId,QuizId)=@id AND IsArchived=0 AND IsScheduleArchived=0 ORDER BY QuizId", connection);
            command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) throw new KeyNotFoundException("Quiz not found.");
            title = reader.GetString(0); audience = reader.GetString(1); questionsJson = reader.GetString(2); maximumScore = reader.GetInt32(3); creator = reader.GetString(4);
        }
        var savedQuestions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(questionsJson, JsonOptions) ?? [];
        if (savedQuestions.Count == 0) throw new InvalidOperationException("Add and save at least one question before scheduling this quiz.");
        const string sql = @"INSERT INTO dbo.PortalQuizzes(QuizKey,Title,CreatedBy,TargetAudience,ScheduledStartAt,ScheduledEndAt,DurationMinutes,QuestionsJson,MaximumScore,Status,ParentQuizId)
VALUES(@key,@title,@createdBy,@audience,@startAt,@endAt,@duration,@questions,@maximumScore,'Scheduled',@parentId); SELECT CAST(SCOPE_IDENTITY() AS INT);";
        await using var insertConnection = new SqlConnection(_connectionString);
        await insertConnection.OpenAsync();
        await using var insert = new SqlCommand(sql, insertConnection);
        insert.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar, 12) { Value = key });
        insert.Parameters.Add(new SqlParameter("@title", SqlDbType.NVarChar, 200) { Value = title });
        insert.Parameters.Add(new SqlParameter("@createdBy", SqlDbType.NVarChar, 150) { Value = creator });
        insert.Parameters.Add(new SqlParameter("@audience", SqlDbType.NVarChar, 200) { Value = audience });
        insert.Parameters.Add(new SqlParameter("@startAt", SqlDbType.DateTime2) { Value = schedule.ScheduledStartAt.ToUniversalTime() });
        insert.Parameters.Add(new SqlParameter("@endAt", SqlDbType.DateTime2) { Value = schedule.ScheduledEndAt.ToUniversalTime() });
        insert.Parameters.Add(new SqlParameter("@duration", SqlDbType.Int) { Value = schedule.DurationMinutes });
        insert.Parameters.Add(new SqlParameter("@questions", SqlDbType.NVarChar, -1) { Value = questionsJson });
        insert.Parameters.Add(new SqlParameter("@maximumScore", SqlDbType.Int) { Value = maximumScore });
        insert.Parameters.Add(new SqlParameter("@parentId", SqlDbType.Int) { Value = quizId });
        var newId = Convert.ToInt32(await insert.ExecuteScalarAsync());
        return (await GetListAsync(accountId, loginHistoryId, newId)).Single();
    }

    public async Task UpdateScheduleAsync(int quizId, int scheduleId, string accountId, long loginHistoryId, SchedulePortalQuizDto schedule)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        if (schedule.ScheduledEndAt <= schedule.ScheduledStartAt) throw new ArgumentException("The end time must be after the start time.");
        if (schedule.DurationMinutes is < 1 or > 300) throw new ArgumentException("Quiz duration must be between 1 and 300 minutes.");
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        const string sql = @"UPDATE dbo.PortalQuizzes
SET ScheduledStartAt=@startAt,ScheduledEndAt=@endAt,DurationMinutes=@duration
WHERE QuizId=@scheduleId AND COALESCE(ParentQuizId,QuizId)=@quizId AND QuizKey IS NOT NULL AND IsArchived=0 AND IsScheduleArchived=0 AND Status<>'Ended';";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@startAt", SqlDbType.DateTime2) { Value = schedule.ScheduledStartAt.ToUniversalTime() });
        command.Parameters.Add(new SqlParameter("@endAt", SqlDbType.DateTime2) { Value = schedule.ScheduledEndAt.ToUniversalTime() });
        command.Parameters.Add(new SqlParameter("@duration", SqlDbType.Int) { Value = schedule.DurationMinutes });
        command.Parameters.Add(new SqlParameter("@scheduleId", SqlDbType.Int) { Value = scheduleId });
        command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        if (await command.ExecuteNonQueryAsync() != 1) throw new KeyNotFoundException("Scheduled quiz run not found.");
    }

    public async Task<List<PortalQuizListItemDto>> GetListAsync(string accountId, long loginHistoryId, int? quizId = null)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        const string sql = @"SELECT COALESCE(q.ParentQuizId,q.QuizId),q.QuizId,q.QuizKey,q.Title,q.CreatedBy,q.CreatedAt,q.TargetAudience,q.ScheduledStartAt,q.ScheduledEndAt,q.Status,q.MaximumScore,q.IsResultsPublished,q.DurationMinutes,
(SELECT COUNT(1) FROM dbo.PortalQuizzes q2 WHERE COALESCE(q2.ParentQuizId,q2.QuizId)=COALESCE(q.ParentQuizId,q.QuizId) AND q2.IsArchived=0 AND q2.IsScheduleArchived=0 AND q2.QuizKey IS NOT NULL) AS UsageFrequency,
COUNT(a.AttemptId) AS AttemptCount,COALESCE(AVG(CAST(a.Score AS DECIMAL(10,2))),0) AS AverageScore,
CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.PortalQuizzes protection WHERE protection.QuizId=COALESCE(q.ParentQuizId,q.QuizId) AND protection.ProtectionPasswordHash IS NOT NULL) THEN 1 ELSE 0 END AS BIT) AS HasProtectionPassword
FROM dbo.PortalQuizzes q LEFT JOIN dbo.PortalQuizAttempts a ON a.QuizId=q.QuizId
WHERE q.IsArchived=0 AND q.IsScheduleArchived=0 AND (@quizId IS NULL OR q.QuizId=@quizId)
GROUP BY q.ParentQuizId,q.QuizId,q.QuizKey,q.Title,q.CreatedBy,q.CreatedAt,q.TargetAudience,q.ScheduledStartAt,q.ScheduledEndAt,q.Status,q.MaximumScore,q.IsResultsPublished,q.DurationMinutes
ORDER BY q.CreatedAt DESC;";
        var result = new List<PortalQuizListItemDto>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId is null ? DBNull.Value : quizId.Value });
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var starts = reader.IsDBNull(7) ? (DateTime?)null : DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc);
            var ends = reader.IsDBNull(8) ? (DateTime?)null : DateTime.SpecifyKind(reader.GetDateTime(8), DateTimeKind.Utc);
            var now = DateTime.UtcNow;
            var status = reader.GetString(9).Equals("Ended", StringComparison.OrdinalIgnoreCase)
                ? "Closed"
                : starts is null || ends is null ? "Draft" : ends < now ? "Closed" : starts > now ? "Upcoming" : "Live";
            result.Add(new PortalQuizListItemDto(reader.GetInt32(0), reader.GetInt32(1), reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetString(3), reader.GetString(4),
                DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc), reader.GetString(6), reader.GetInt32(13), starts, ends,
                reader.GetInt32(12), reader.GetBoolean(11), status, reader.GetInt32(14), reader.GetDecimal(15), reader.GetInt32(10), reader.GetBoolean(16)));
        }
        return result;
    }

    public async Task EndQuizAsync(int scheduleId, string accountId, long loginHistoryId)
    {
        await EnsureLiveAttemptSchemaAsync();
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            const string lookup = @"SELECT Status,ScheduledStartAt,ScheduledEndAt,QuestionsJson
FROM dbo.PortalQuizzes WITH (UPDLOCK,HOLDLOCK)
WHERE QuizId=@scheduleId AND QuizKey IS NOT NULL AND IsArchived=0 AND IsScheduleArchived=0";
            string status; string questionsJson; DateTime starts; DateTime ends;
            await using (var command = new SqlCommand(lookup, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@scheduleId", SqlDbType.Int) { Value = scheduleId });
                await using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) throw new KeyNotFoundException("Scheduled quiz not found.");
                status = reader.GetString(0);
                starts = DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc);
                ends = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc);
                questionsJson = reader.GetString(3);
            }
            var wasAlreadyEnded = status.Equals("Ended", StringComparison.OrdinalIgnoreCase);
            var now = DateTime.UtcNow;
            if (!wasAlreadyEnded && (now < starts || now >= ends))
                throw new InvalidOperationException("Only a currently live quiz can be ended manually.");
            var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(questionsJson, JsonOptions) ?? [];
            var activeAttempts = new List<(long AttemptId, List<List<int>> Answers)>();
            const string activeLookup = @"SELECT AttemptId,AnswersJson FROM dbo.PortalQuizAttempts WITH (UPDLOCK,HOLDLOCK)
WHERE QuizId=@scheduleId AND HasStarted=1 AND SubmittedAt IS NULL AND IsBlacklisted=0";
            await using (var attemptsCommand = new SqlCommand(activeLookup, connection, transaction))
            {
                attemptsCommand.Parameters.Add(new SqlParameter("@scheduleId", SqlDbType.Int) { Value = scheduleId });
                await using var reader = await attemptsCommand.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var answers = reader.IsDBNull(1) ? [] : JsonSerializer.Deserialize<List<List<int>>>(reader.GetString(1), JsonOptions) ?? [];
                    activeAttempts.Add((reader.GetInt64(0), answers));
                }
            }
            foreach (var attempt in activeAttempts)
            {
                var score = CalculateScore(questions, attempt.Answers);
                await using var finalize = new SqlCommand(@"UPDATE dbo.PortalQuizAttempts
SET Score=@score,SubmittedAt=@submittedAt,SubmissionReason=N'ManualClosure'
WHERE AttemptId=@attemptId AND SubmittedAt IS NULL AND IsBlacklisted=0", connection, transaction);
                finalize.Parameters.Add(new SqlParameter("@score", SqlDbType.Int) { Value = score });
                finalize.Parameters.Add(new SqlParameter("@submittedAt", SqlDbType.DateTime2) { Value = now });
                finalize.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attempt.AttemptId });
                await finalize.ExecuteNonQueryAsync();
            }
            if (!wasAlreadyEnded)
            {
                const string update = "UPDATE dbo.PortalQuizzes SET Status='Ended' WHERE QuizId=@scheduleId AND IsArchived=0 AND IsScheduleArchived=0 AND Status<>'Ended'";
                await using var updateCommand = new SqlCommand(update, connection, transaction);
                updateCommand.Parameters.Add(new SqlParameter("@scheduleId", SqlDbType.Int) { Value = scheduleId });
                if (await updateCommand.ExecuteNonQueryAsync() != 1) throw new InvalidOperationException("This quiz could not be ended.");
            }
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PortalQuizEditDto> GetEditableAsync(int quizId, int scheduleId, string accountId, long loginHistoryId, string protectionPassword)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await VerifyProtectionPasswordAsync(quizId, protectionPassword);
        return await ReadQuizDetailsAsync(quizId, scheduleId);
    }

    public async Task<PortalQuizEditDto> GetPreviewAsync(int quizId, int scheduleId, string accountId, long loginHistoryId)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        return await ReadQuizDetailsAsync(quizId, scheduleId);
    }

    private async Task<PortalQuizEditDto> ReadQuizDetailsAsync(int quizId, int scheduleId)
    {
        const string sql = @"SELECT s.Title,s.CreatedBy,s.TargetAudience,s.ScheduledStartAt,s.ScheduledEndAt,s.DurationMinutes,s.QuestionsJson
FROM dbo.PortalQuizzes q JOIN dbo.PortalQuizzes s ON COALESCE(s.ParentQuizId,s.QuizId)=COALESCE(q.ParentQuizId,q.QuizId)
WHERE q.QuizId=COALESCE(q.ParentQuizId,q.QuizId) AND q.QuizId=@id AND q.IsArchived=0 AND s.QuizId=CASE WHEN @scheduleId=0 THEN @id ELSE @scheduleId END AND s.IsArchived=0 AND s.IsScheduleArchived=0";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
        command.Parameters.Add(new SqlParameter("@scheduleId", SqlDbType.Int) { Value = scheduleId });
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) throw new KeyNotFoundException("Quiz not found.");
        return new PortalQuizEditDto(quizId, scheduleId == 0 ? quizId : scheduleId, reader.GetString(0), reader.GetString(1), reader.GetString(2),
            reader.IsDBNull(3) ? null : DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc),
            reader.IsDBNull(4) ? null : DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc),
            reader.GetInt32(5), JsonSerializer.Deserialize<List<QuizQuestionDto>>(reader.GetString(6), JsonOptions) ?? []);
    }

    public async Task UpdateAsync(int quizId, string accountId, long loginHistoryId, UpdatePortalQuizDto dto)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await VerifyProtectionPasswordAsync(quizId, dto.ProtectionPassword ?? string.Empty);
        if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.CreatedBy) || string.IsNullOrWhiteSpace(dto.TargetAudience))
            throw new ArgumentException("Quiz title, creator, and target audience are required.");
        if (dto.CreatedBy.Trim().Length > 150) throw new ArgumentException("Creator name must be 150 characters or fewer.");
        if (dto.ScheduledStartAt.HasValue != dto.ScheduledEndAt.HasValue)
            throw new ArgumentException("Provide both schedule dates or leave both empty to save an unscheduled quiz.");
        if (dto.ScheduledStartAt.HasValue && dto.ScheduledEndAt <= dto.ScheduledStartAt)
            throw new ArgumentException("Quiz end time must be after its start time.");
        if (dto.DurationMinutes is < 1 or > 300) throw new ArgumentException("Quiz duration must be between 1 and 300 minutes.");
        if (dto.Questions is null) throw new ArgumentException("Questions cannot be null.");
        if (dto.Questions.Count > 0) ValidateQuestions(dto.Questions);
        var sql = @"DECLARE @baseUpdated INT=0;
UPDATE dbo.PortalQuizzes
SET Title=@title,CreatedBy=@createdBy,TargetAudience=@audience,DurationMinutes=@duration,QuestionsJson=@questions,MaximumScore=@maximumScore
WHERE COALESCE(ParentQuizId,QuizId)=@id AND IsArchived=0 AND IsScheduleArchived=0 AND NOT EXISTS(SELECT 1 FROM dbo.PortalQuizAttempts a JOIN dbo.PortalQuizzes q2 ON q2.QuizId=a.QuizId WHERE COALESCE(q2.ParentQuizId,q2.QuizId)=@id);
SET @baseUpdated=@@ROWCOUNT;
IF @baseUpdated>0 AND @startAt IS NOT NULL AND @endAt IS NOT NULL
UPDATE dbo.PortalQuizzes SET ScheduledStartAt=@startAt,ScheduledEndAt=@endAt,DurationMinutes=@duration
WHERE QuizId=@scheduleId AND COALESCE(ParentQuizId,QuizId)=@id AND IsArchived=0 AND IsScheduleArchived=0;
SELECT @baseUpdated;";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@title", SqlDbType.NVarChar, 200) { Value = dto.Title.Trim() });
        command.Parameters.Add(new SqlParameter("@createdBy", SqlDbType.NVarChar, 150) { Value = dto.CreatedBy.Trim() });
        command.Parameters.Add(new SqlParameter("@audience", SqlDbType.NVarChar, 200) { Value = dto.TargetAudience.Trim() });
        command.Parameters.Add(new SqlParameter("@startAt", SqlDbType.DateTime2) { Value = dto.ScheduledStartAt.HasValue ? dto.ScheduledStartAt.Value.ToUniversalTime() : DBNull.Value });
        command.Parameters.Add(new SqlParameter("@endAt", SqlDbType.DateTime2) { Value = dto.ScheduledEndAt.HasValue ? dto.ScheduledEndAt.Value.ToUniversalTime() : DBNull.Value });
        command.Parameters.Add(new SqlParameter("@duration", SqlDbType.Int) { Value = dto.DurationMinutes });
        command.Parameters.Add(new SqlParameter("@questions", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(dto.Questions, JsonOptions) });
        command.Parameters.Add(new SqlParameter("@maximumScore", SqlDbType.Int) { Value = dto.Questions.Sum(question => question.Marks) });
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
        command.Parameters.Add(new SqlParameter("@scheduleId", SqlDbType.Int) { Value = dto.ScheduleId > 0 ? dto.ScheduleId : quizId });
        if (Convert.ToInt32(await command.ExecuteScalarAsync()) > 0) return;
        await using var exists = new SqlCommand("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.PortalQuizzes WHERE COALESCE(ParentQuizId,QuizId)=@id AND IsArchived=0) THEN 1 ELSE 0 END", connection);
        exists.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
        if (Convert.ToInt32(await exists.ExecuteScalarAsync()) == 0) throw new KeyNotFoundException("Quiz not found.");
        throw new InvalidOperationException("A quiz with student attempts cannot be edited. Schedule a new run instead.");
    }

    public async Task ArchiveAsync(int scheduleId, string accountId, long loginHistoryId, string protectionPassword)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await VerifyProtectionPasswordAsync(scheduleId, protectionPassword);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("UPDATE dbo.PortalQuizzes SET IsScheduleArchived=1 WHERE QuizId=@id AND IsArchived=0 AND IsScheduleArchived=0", connection);
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = scheduleId });
        if (await command.ExecuteNonQueryAsync() != 1) throw new KeyNotFoundException("Quiz not found.");
    }

    public async Task SetOrVerifyProtectionPasswordAsync(int quizId, string accountId, long loginHistoryId, string password)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        var hash = HashProtectionPassword(password);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var read = new SqlCommand("SELECT ProtectionPasswordHash FROM dbo.PortalQuizzes WHERE QuizId=COALESCE((SELECT ParentQuizId FROM dbo.PortalQuizzes WHERE QuizId=@id),@id) AND IsArchived=0", connection);
        read.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
        var value = await read.ExecuteScalarAsync();
        if (value is null) throw new KeyNotFoundException("Quiz not found.");
        var currentHash = value == DBNull.Value ? null : Convert.ToString(value);
        if (currentHash is null)
        {
            await using var set = new SqlCommand("UPDATE dbo.PortalQuizzes SET ProtectionPasswordHash=@hash WHERE QuizId=COALESCE((SELECT ParentQuizId FROM dbo.PortalQuizzes WHERE QuizId=@id),@id) AND ProtectionPasswordHash IS NULL AND IsArchived=0", connection);
            set.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
            set.Parameters.Add(new SqlParameter("@hash", SqlDbType.NVarChar, 256) { Value = hash });
            if (await set.ExecuteNonQueryAsync() == 1) return;
            await using var reread = new SqlCommand("SELECT ProtectionPasswordHash FROM dbo.PortalQuizzes WHERE QuizId=COALESCE((SELECT ParentQuizId FROM dbo.PortalQuizzes WHERE QuizId=@id),@id) AND IsArchived=0", connection);
            reread.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
            currentHash = Convert.ToString(await reread.ExecuteScalarAsync());
        }
        if (!VerifyProtectionPassword(password, currentHash)) throw new UnauthorizedAccessException("That quiz password is incorrect.");
    }

    private async Task VerifyProtectionPasswordAsync(int quizId, string password)
    {
        if (string.IsNullOrWhiteSpace(password)) throw new UnauthorizedAccessException("Enter the password for this quiz.");
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT ProtectionPasswordHash FROM dbo.PortalQuizzes WHERE QuizId=COALESCE((SELECT ParentQuizId FROM dbo.PortalQuizzes WHERE QuizId=@id),@id) AND IsArchived=0", connection);
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
        var value = await command.ExecuteScalarAsync();
        if (value is null) throw new KeyNotFoundException("Quiz not found.");
        var storedHash = value == DBNull.Value ? null : Convert.ToString(value);
        if (!VerifyProtectionPassword(password, storedHash)) throw new UnauthorizedAccessException(storedHash is null ? "Set a quiz password before editing or deleting this quiz." : "That quiz password is incorrect.");
    }

    private static string HashProtectionPassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 7 || password.Length > 128)
            throw new ArgumentException("Set a quiz password between 7 and 128 characters.");
        const int iterations = 210_000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return $"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyProtectionPassword(string password, string? encodedHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(encodedHash)) return false;
        var parts = encodedHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations)) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException) { return false; }
    }

    public async Task<PortalQuizAttemptDto> JoinAsync(JoinPortalQuizDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.QuizKey) || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Usn)
            || string.IsNullOrWhiteSpace(dto.Semester) || string.IsNullOrWhiteSpace(dto.Section))
            throw new ArgumentException("Enter your name, USN, department, semester, section, and quiz key.");
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            const string lookup = "SELECT QuizId,Title,QuestionsJson,ScheduledStartAt,ScheduledEndAt,DurationMinutes,Status FROM dbo.PortalQuizzes WHERE QuizKey=@key AND IsArchived=0 AND IsScheduleArchived=0";
            int quizId; string title; string questionsJson; string quizStatus; DateTime starts; DateTime ends; DateTime startedAt; int durationMinutes;
            await using (var command = new SqlCommand(lookup, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar, 12) { Value = dto.QuizKey.Trim().ToUpperInvariant() });
                await using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) throw new KeyNotFoundException("That quiz key was not found.");
                quizId = reader.GetInt32(0); title = reader.GetString(1); questionsJson = reader.GetString(2);
                starts = DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc); ends = DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc);
                durationMinutes = reader.GetInt32(5);
                quizStatus = reader.GetString(6);
            }
            if (quizStatus.Equals("Ended", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("This quiz has been ended by the coordinator.");
            var now = DateTime.UtcNow;
            if (now < starts || now > ends) throw new InvalidOperationException(now < starts ? "This quiz has not opened yet." : "This quiz is closed.");
            long attemptId; string userId; bool hasStarted;
            List<List<int>> savedAnswers = [];
            const string existingSql = "SELECT TOP (1) AttemptId,SubmittedAt,IsBlacklisted,StartedAt,AnswersJson,UserId,HasStarted FROM dbo.PortalQuizAttempts WHERE QuizId=@quizId AND Usn=@usn ORDER BY StartedAt DESC,AttemptId DESC";
            await using (var command = new SqlCommand(existingSql, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
                command.Parameters.Add(new SqlParameter("@usn", SqlDbType.NVarChar, 30) { Value = dto.Usn.Trim().ToUpperInvariant() });
                await using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    if (reader.GetBoolean(2)) throw new InvalidOperationException("This attempt has been blocked by the faculty.");
                    if (!reader.IsDBNull(1)) throw new InvalidOperationException("This USN has already submitted this quiz.");
                    attemptId = reader.GetInt64(0);
                    startedAt = DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc);
                    if (!reader.IsDBNull(4)) savedAnswers = JsonSerializer.Deserialize<List<List<int>>>(reader.GetString(4), JsonOptions) ?? [];
                    userId = reader.GetString(5);
                    hasStarted = reader.GetBoolean(6);
                }
                else { attemptId = 0; userId = string.Empty; hasStarted = false; startedAt = default; }
            }
            if (attemptId == 0)
            {
                await using (var userIdCommand = new SqlCommand("SELECT CONCAT(N'UId',COUNT_BIG(1)+1) FROM dbo.PortalQuizAttempts WITH (UPDLOCK,HOLDLOCK) WHERE QuizId=@quizId", connection, transaction))
                {
                    userIdCommand.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
                    userId = Convert.ToString(await userIdCommand.ExecuteScalarAsync()) ?? throw new InvalidOperationException("Could not assign a live quiz user ID.");
                }
                const string insert = @"INSERT INTO dbo.PortalQuizAttempts(QuizId,Name,Usn,Semester,Section,Department,UserId,HasStarted) VALUES(@quizId,@name,@usn,@semester,@section,@department,@userId,0); SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";
                await using var command = new SqlCommand(insert, connection, transaction);
                command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
                command.Parameters.Add(new SqlParameter("@name", SqlDbType.NVarChar, 150) { Value = dto.Name.Trim() });
                command.Parameters.Add(new SqlParameter("@usn", SqlDbType.NVarChar, 30) { Value = dto.Usn.Trim().ToUpperInvariant() });
                command.Parameters.Add(new SqlParameter("@semester", SqlDbType.NVarChar, 30) { Value = dto.Semester.Trim() });
                command.Parameters.Add(new SqlParameter("@section", SqlDbType.NVarChar, 30) { Value = dto.Section.Trim().ToUpperInvariant() });
                command.Parameters.Add(new SqlParameter("@department", SqlDbType.NVarChar, 200) { Value = dto.Department.Trim() });
                command.Parameters.Add(new SqlParameter("@userId", SqlDbType.NVarChar, 20) { Value = userId });
                attemptId = Convert.ToInt64(await command.ExecuteScalarAsync());
                await using var startedAtCommand = new SqlCommand("SELECT StartedAt FROM dbo.PortalQuizAttempts WHERE AttemptId=@attemptId", connection, transaction);
                startedAtCommand.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
                startedAt = DateTime.SpecifyKind(Convert.ToDateTime(await startedAtCommand.ExecuteScalarAsync()), DateTimeKind.Utc);
            }
            if (hasStarted && DateTime.UtcNow > new[] { startedAt.AddMinutes(durationMinutes), ends }.Min())
                throw new InvalidOperationException("The whole-quiz time limit for this attempt has ended.");
            await transaction.CommitAsync();
            var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(questionsJson, JsonOptions) ?? [];
            return new PortalQuizAttemptDto(attemptId, quizId, title, dto.QuizKey.Trim().ToUpperInvariant(), ends, startedAt, durationMinutes,
                questions.Select(question => new PortalQuizQuestionViewDto(question.QuestionLabel, question.QuestionText, question.Options,
                    question.AnswerTimeSeconds, question.Marks, question.QuestionType, question.Images ?? [])).ToList(), savedAnswers, userId, hasStarted);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            await transaction.RollbackAsync();
            throw new InvalidOperationException("This USN has already attempted this quiz.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PortalQuizStartedAttemptDto> StartAttemptAsync(long attemptId)
    {
        await EnsureLiveAttemptSchemaAsync();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            const string lookup = @"SELECT a.HasStarted,a.StartedAt,a.SubmittedAt,a.IsBlacklisted,q.ScheduledStartAt,q.ScheduledEndAt,q.DurationMinutes,q.Status
FROM dbo.PortalQuizAttempts a INNER JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId
WHERE a.AttemptId=@attemptId AND q.IsArchived=0 AND q.IsScheduleArchived=0";
            bool hasStarted; DateTime startedAt; DateTime? submittedAt; bool disqualified; DateTime scheduledStartAt; DateTime scheduledEndAt; int durationMinutes; string quizStatus;
            await using (var command = new SqlCommand(lookup, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
                await using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) throw new KeyNotFoundException("Quiz attempt not found.");
                hasStarted = reader.GetBoolean(0);
                startedAt = DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc);
                submittedAt = reader.IsDBNull(2) ? null : reader.GetDateTime(2);
                disqualified = reader.GetBoolean(3);
                scheduledStartAt = DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc);
                scheduledEndAt = DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc);
                durationMinutes = reader.GetInt32(6);
                quizStatus = reader.GetString(7);
            }
            if (quizStatus.Equals("Ended", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("This quiz has been ended by the coordinator.");
            if (disqualified) throw new InvalidOperationException("This attempt has been blocked by the faculty.");
            if (submittedAt.HasValue) throw new InvalidOperationException("This quiz attempt has already been submitted.");
            var now = DateTime.UtcNow;
            if (now < scheduledStartAt || now > scheduledEndAt) throw new InvalidOperationException("The quiz is outside its scheduled time window.");
            if (!hasStarted)
            {
                startedAt = now;
                await using var start = new SqlCommand("UPDATE dbo.PortalQuizAttempts SET HasStarted=1,StartedAt=@startedAt,ReattemptPending=0 WHERE AttemptId=@attemptId AND HasStarted=0 AND SubmittedAt IS NULL AND IsBlacklisted=0", connection, transaction);
                start.Parameters.Add(new SqlParameter("@startedAt", SqlDbType.DateTime2) { Value = startedAt });
                start.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
                if (await start.ExecuteNonQueryAsync() != 1) throw new InvalidOperationException("Could not start this quiz attempt.");
            }
            if (now > new[] { startedAt.AddMinutes(durationMinutes), scheduledEndAt }.Min())
                throw new InvalidOperationException("The whole-quiz time limit for this attempt has ended.");
            await transaction.CommitAsync();
            return new PortalQuizStartedAttemptDto(startedAt);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PortalQuizSubmissionConfirmationDto> SubmitAsync(long attemptId, SubmitPortalQuizDto dto)
    {
        await EnsureLiveAttemptSchemaAsync();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
        try
        {
            const string lookup = @"SELECT q.QuestionsJson,a.SubmittedAt,a.IsBlacklisted,a.StartedAt,q.DurationMinutes,q.ScheduledEndAt,q.Status FROM dbo.PortalQuizAttempts a JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId WHERE a.AttemptId=@attemptId";
            string json; DateTime startedAt; DateTime scheduledEndAt; int durationMinutes;
            await using (var command = new SqlCommand(lookup, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
                await using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) throw new KeyNotFoundException("Quiz attempt not found.");
                json = reader.GetString(0);
                if (reader.GetBoolean(2)) throw new InvalidOperationException("This attempt has been blocked by the faculty.");
                if (!reader.IsDBNull(1)) throw new InvalidOperationException("This quiz attempt has already been submitted.");
                startedAt = DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc);
                durationMinutes = reader.GetInt32(4);
                scheduledEndAt = DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc);
                if (reader.GetString(6).Equals("Ended", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("This quiz has been ended by the coordinator.");
            }
            if (DateTime.UtcNow > new[] { startedAt.AddMinutes(durationMinutes), scheduledEndAt }.Min().AddSeconds(10) && !dto.WasTimerSubmission)
                throw new InvalidOperationException("The whole-quiz time limit has ended.");
            var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(json, JsonOptions) ?? [];
            if (!dto.WasViolationSubmission && !dto.WasTimerSubmission &&
                (dto.Answers is null || dto.Answers.Count < questions.Count ||
                 Enumerable.Range(0, questions.Count).Any(index => dto.Answers[index] is not { Count: > 0 })))
                throw new InvalidOperationException("Answer every question before submitting the quiz.");
            var score = CalculateScore(questions, dto.Answers);
            var submittedAt = DateTime.UtcNow;
            var attemptDeadline = new[] { startedAt.AddMinutes(durationMinutes), scheduledEndAt }.Min();
            var submissionReason = dto.WasViolationSubmission ? "Violations" : dto.WasTimerSubmission || submittedAt >= attemptDeadline ? "TimerExpiry" : "Completed";
            await using (var command = new SqlCommand("UPDATE dbo.PortalQuizAttempts SET Score=@score,AnswersJson=@answers,SubmittedAt=@submittedAt,WasViolated=@wasViolated,SubmissionReason=@submissionReason WHERE AttemptId=@attemptId AND SubmittedAt IS NULL", connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@score", SqlDbType.Int) { Value = score });
                command.Parameters.Add(new SqlParameter("@answers", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(dto.Answers, JsonOptions) });
                command.Parameters.Add(new SqlParameter("@submittedAt", SqlDbType.DateTime2) { Value = submittedAt });
                command.Parameters.Add(new SqlParameter("@wasViolated", SqlDbType.Bit) { Value = dto.WasViolationSubmission });
                command.Parameters.Add(new SqlParameter("@submissionReason", SqlDbType.NVarChar, 40) { Value = submissionReason });
                command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
                if (await command.ExecuteNonQueryAsync() != 1) throw new InvalidOperationException("This quiz attempt has already been submitted.");
            }
            await transaction.CommitAsync();
            return new PortalQuizSubmissionConfirmationDto("The quiz has been successfully submitted. Wait for the results announcement.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> IsAttemptEndedAsync(long attemptId)
    {
        await EnsureLiveAttemptSchemaAsync();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(@"SELECT a.QuizId,q.Status,q.ScheduledEndAt,a.SubmittedAt
FROM dbo.PortalQuizAttempts a INNER JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId WHERE a.AttemptId=@attemptId", connection);
        command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
        int quizId; string status; DateTime? scheduledEndAt; bool submitted;
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) throw new KeyNotFoundException("Quiz attempt not found.");
            quizId = reader.GetInt32(0);
            status = reader.GetString(1);
            scheduledEndAt = reader.IsDBNull(2) ? null : DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc);
            submitted = !reader.IsDBNull(3);
        }
        if (!submitted && (status.Equals("Ended", StringComparison.OrdinalIgnoreCase) || scheduledEndAt <= DateTime.UtcNow))
            await FinalizeScheduleAttemptsAsync(quizId, status.Equals("Ended", StringComparison.OrdinalIgnoreCase) ? "ManualClosure" : "TimerExpiry");
        return submitted || status.Equals("Ended", StringComparison.OrdinalIgnoreCase) || scheduledEndAt <= DateTime.UtcNow;
    }

    private static int CalculateScore(IReadOnlyList<QuizQuestionDto> questions, IReadOnlyList<List<int>> answers)
    {
        var score = 0;
        for (var index = 0; index < questions.Count; index++)
        {
            var selected = index < answers.Count ? answers[index].Distinct().Order().ToList() : [];
            var correct = questions[index].QuestionType.Equals("Multiple Choice", StringComparison.OrdinalIgnoreCase)
                ? questions[index].CorrectOptionIndexes.Distinct().Order().SequenceEqual(selected)
                : selected.Count == 1 && selected[0] == questions[index].CorrectOptionIndex;
            if (correct) score += questions[index].Marks;
        }
        return score;
    }

    public async Task SaveProgressAsync(long attemptId, PortalQuizAttemptProgressDto dto)
    {
        const string sql = @"UPDATE a SET AnswersJson=@answers
FROM dbo.PortalQuizAttempts a JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId
WHERE a.AttemptId=@attemptId AND a.SubmittedAt IS NULL AND a.IsBlacklisted=0 AND q.Status<>'Ended'
AND q.ScheduledEndAt>SYSUTCDATETIME() AND DATEADD(MINUTE,q.DurationMinutes,a.StartedAt)>SYSUTCDATETIME()";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@answers", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(dto.Answers, JsonOptions) });
        command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
        if (await command.ExecuteNonQueryAsync() != 1) throw new InvalidOperationException("This quiz attempt is closed or blocked.");
    }

    public async Task<List<PortalQuizLiveParticipantDto>> GetLiveParticipantsAsync(int quizId, string accountId, long loginHistoryId)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await EnsureLiveAttemptSchemaAsync();
        await FinalizeClosedScheduleIfNeededAsync(quizId);
        const string sql = @";WITH RankedAttempts AS
(
    SELECT a.AttemptId,a.UserId,a.HasStarted,a.Name,a.Usn,a.Department,a.Semester,a.Section,a.SubmittedAt,a.IsBlacklisted,a.AnswersJson,
           q.QuestionsJson,q.ScheduledStartAt,q.ScheduledEndAt,a.WasViolated,a.SubmissionReason,a.ReattemptPending,
           ROW_NUMBER() OVER(PARTITION BY a.Usn ORDER BY a.StartedAt DESC,a.AttemptId DESC) AS AttemptRank
    FROM dbo.PortalQuizAttempts a INNER JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId
    WHERE a.QuizId=@quizId AND q.IsArchived=0 AND q.IsScheduleArchived=0
)
SELECT AttemptId,UserId,HasStarted,Name,Usn,Department,Semester,Section,SubmittedAt,IsBlacklisted,AnswersJson,QuestionsJson,ScheduledStartAt,ScheduledEndAt,WasViolated,SubmissionReason,ReattemptPending
FROM RankedAttempts WHERE AttemptRank=1 AND ReattemptPending=0 ORDER BY Name";
        var result = new List<PortalQuizLiveParticipantDto>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var hasStarted = reader.GetBoolean(2);
            var submitted = !reader.IsDBNull(8);
            var disqualified = reader.GetBoolean(9);
            var answers = reader.IsDBNull(10) ? [] : JsonSerializer.Deserialize<List<List<int>>>(reader.GetString(10), JsonOptions) ?? [];
            var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(reader.GetString(11), JsonOptions) ?? [];
            var starts = DateTime.SpecifyKind(reader.GetDateTime(12), DateTimeKind.Utc);
            var ends = DateTime.SpecifyKind(reader.GetDateTime(13), DateTimeKind.Utc);
            var violated = reader.GetBoolean(14);
            var submissionReason = reader.IsDBNull(15) ? null : reader.GetString(15);
            var answeredCount = answers.Count(answer => answer.Count > 0);
            var completedAllQuestions = submitted && questions.Count > 0 && answeredCount >= questions.Count;
            var canReattempt = (disqualified || violated || submitted && !completedAllQuestions)
                && submissionReason is not ("ManualClosure" or "TimerExpiry") && DateTime.UtcNow >= starts && DateTime.UtcNow <= ends;
            var remarks = submissionReason switch
            {
                "Violations" => "Auto-Submitted Due to Violations",
                "ManualClosure" => "Auto-Submitted Due to Manual Quiz Closure",
                "TimerExpiry" => "Auto-Submitted Due to Timer Expiry",
                "Completed" => "Successfully Completed",
                _ when violated => "Auto-Submitted Due to Violations",
                _ when submitted => "Successfully Completed",
                _ => "—"
            };
            result.Add(new PortalQuizLiveParticipantDto(reader.GetInt64(0), reader.GetString(1), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
                disqualified ? "Disqualified" : violated ? "Violated" : submitted ? "Completed" : hasStarted ? "In Progress" : "Joined", answeredCount, questions.Count, remarks, canReattempt));
        }
        return result;
    }

    private async Task EnsureLiveAttemptSchemaAsync()
    {
        if (Volatile.Read(ref _liveSchemaEnsured) == 1) return;
        await LiveSchemaGate.WaitAsync();
        try
        {
            if (_liveSchemaEnsured == 1) return;
            const string ensureColumnsSql = @"
IF OBJECT_ID(N'dbo.PortalQuizAttempts', N'U') IS NULL
    THROW 50001, 'The quiz attempts table is missing.', 1;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'UserId') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD UserId NVARCHAR(20) NULL;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'HasStarted') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD HasStarted BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_HasStarted DEFAULT 1 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'WasViolated') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD WasViolated BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_WasViolated DEFAULT 0 WITH VALUES;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'SubmissionReason') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD SubmissionReason NVARCHAR(40) NULL;
IF COL_LENGTH(N'dbo.PortalQuizAttempts', N'ReattemptPending') IS NULL
    ALTER TABLE dbo.PortalQuizAttempts ADD ReattemptPending BIT NOT NULL CONSTRAINT DF_PortalQuizAttempts_ReattemptPending DEFAULT 0 WITH VALUES;";
            const string backfillSubmissionReasonSql = @"UPDATE dbo.PortalQuizAttempts
SET SubmissionReason=CASE WHEN WasViolated=1 THEN N'Violations' ELSE N'Completed' END
WHERE SubmissionReason IS NULL AND SubmittedAt IS NOT NULL;";
            const string backfillSql = @";WITH MissingUserIds AS
(
    SELECT AttemptId,QuizId,ROW_NUMBER() OVER(PARTITION BY QuizId ORDER BY StartedAt,AttemptId) AS SequenceNumber
    FROM dbo.PortalQuizAttempts WHERE UserId IS NULL
)
UPDATE attempt
SET UserId=CONCAT(N'UId',CONVERT(NVARCHAR(15),COALESCE((SELECT MAX(TRY_CONVERT(BIGINT,SUBSTRING(existing.UserId,4,16)))
    FROM dbo.PortalQuizAttempts existing WHERE existing.QuizId=missing.QuizId AND existing.UserId IS NOT NULL),0)+missing.SequenceNumber))
FROM dbo.PortalQuizAttempts attempt INNER JOIN MissingUserIds missing ON missing.AttemptId=attempt.AttemptId;";
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            await using (var ensureColumns = new SqlCommand(ensureColumnsSql, connection))
                await ensureColumns.ExecuteNonQueryAsync();
            await using (var backfillSubmissionReason = new SqlCommand(backfillSubmissionReasonSql, connection))
                await backfillSubmissionReason.ExecuteNonQueryAsync();
            await using (var backfill = new SqlCommand(backfillSql, connection))
                await backfill.ExecuteNonQueryAsync();
            await using (var ensureIndex = new SqlCommand(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.PortalQuizAttempts') AND name=N'UX_PortalQuizAttempts_QuizUserId')
    CREATE UNIQUE INDEX UX_PortalQuizAttempts_QuizUserId ON dbo.PortalQuizAttempts(QuizId,UserId);", connection))
                await ensureIndex.ExecuteNonQueryAsync();
            Volatile.Write(ref _liveSchemaEnsured, 1);
        }
        finally { LiveSchemaGate.Release(); }
    }

    public async Task<long> AllowReattemptAsync(int quizId, long attemptId, string accountId, long loginHistoryId)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await EnsureLiveAttemptSchemaAsync();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            const string lookup = @"SELECT a.SubmittedAt,a.IsBlacklisted,a.WasViolated,q.ScheduledStartAt,q.ScheduledEndAt,q.Status,a.AnswersJson,q.QuestionsJson
FROM dbo.PortalQuizAttempts a INNER JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId
WHERE a.QuizId=@quizId AND a.AttemptId=@attemptId AND q.IsArchived=0 AND q.IsScheduleArchived=0";
            DateTime starts; DateTime ends; string quizStatus; bool completed; bool disqualified; bool violated; List<List<int>> answers; List<QuizQuestionDto> questions;
            await using (var command = new SqlCommand(lookup, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
                command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
                await using var reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync()) throw new KeyNotFoundException("Quiz participant not found.");
                completed = !reader.IsDBNull(0); disqualified = reader.GetBoolean(1); violated = reader.GetBoolean(2);
                starts = DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc); ends = DateTime.SpecifyKind(reader.GetDateTime(4), DateTimeKind.Utc);
                quizStatus = reader.GetString(5);
                answers = reader.IsDBNull(6) ? [] : JsonSerializer.Deserialize<List<List<int>>>(reader.GetString(6), JsonOptions) ?? [];
                questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(reader.GetString(7), JsonOptions) ?? [];
            }
            var now = DateTime.UtcNow;
            if (quizStatus.Equals("Ended", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("This quiz has ended. Reattempts are no longer available.");
            if (now < starts || now > ends) throw new InvalidOperationException("Reattempts are only available while the quiz is scheduled and open.");
            if (!completed && !disqualified && !violated) throw new InvalidOperationException("Only completed or violated students can be allowed to reattempt.");
            if (completed && !disqualified && !violated && questions.Count > 0 && answers.Count(answer => answer.Count > 0) >= questions.Count)
                throw new InvalidOperationException("This student answered every question. A reattempt is not available.");
            const string reopen = @"UPDATE dbo.PortalQuizAttempts
SET SubmittedAt=NULL,Score=NULL,IsBlacklisted=0,WasViolated=0,HasStarted=0,ReattemptPending=1,SubmissionReason=NULL,
    AnswersJson=CASE WHEN @freshAttempt=1 THEN N'[]' ELSE AnswersJson END,StartedAt=SYSUTCDATETIME()
WHERE QuizId=@quizId AND AttemptId=@attemptId AND (SubmittedAt IS NOT NULL OR IsBlacklisted=1 OR WasViolated=1)";
            await using var reopenCommand = new SqlCommand(reopen, connection, transaction);
            reopenCommand.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
            reopenCommand.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
            reopenCommand.Parameters.Add(new SqlParameter("@freshAttempt", SqlDbType.Bit) { Value = violated || disqualified });
            if (await reopenCommand.ExecuteNonQueryAsync() != 1) throw new InvalidOperationException("This student attempt is already active or cannot be reopened.");
            await transaction.CommitAsync();
            return attemptId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task BlacklistAttemptAsync(int quizId, long attemptId, string accountId, long loginHistoryId)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        const string sql = "UPDATE dbo.PortalQuizAttempts SET IsBlacklisted=1 WHERE QuizId=@quizId AND AttemptId=@attemptId AND IsBlacklisted=0";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        command.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attemptId });
        if (await command.ExecuteNonQueryAsync() != 1) throw new KeyNotFoundException("Active quiz participant not found.");
    }

    public async Task<PortalQuizReportDto> GetReportAsync(int quizId, string accountId, long loginHistoryId)
    {
        await EnsureLiveAttemptSchemaAsync();
        var quiz = (await GetListAsync(accountId, loginHistoryId, quizId)).SingleOrDefault() ?? throw new KeyNotFoundException("Quiz not found.");
        if (quiz.Status.Equals("Closed", StringComparison.OrdinalIgnoreCase))
        {
            var closureReason = quiz.ScheduledEndAt <= DateTime.UtcNow ? "TimerExpiry" : "ManualClosure";
            await FinalizeScheduleAttemptsAsync(quizId, closureReason);
            quiz = (await GetListAsync(accountId, loginHistoryId, quizId)).Single();
        }
        var attempts = new List<PortalQuizReportRowDto>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        const string sql = @";WITH RankedResults AS
(
    SELECT Name,Usn,Department,Semester,Section,Score,StartedAt,SubmittedAt,
           ROW_NUMBER() OVER(PARTITION BY Usn ORDER BY StartedAt DESC,AttemptId DESC) AS AttemptRank
    FROM dbo.PortalQuizAttempts
    WHERE QuizId=@id AND IsBlacklisted=0 AND WasViolated=0
)
SELECT Name,Usn,Department,Semester,Section,Score,StartedAt,SubmittedAt
FROM RankedResults WHERE AttemptRank=1 ORDER BY Name,Usn";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@id", SqlDbType.Int) { Value = quizId });
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var score = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
            attempts.Add(new PortalQuizReportRowDto(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), score,
                quiz.MaximumScore, DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc), reader.IsDBNull(7) ? null : DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc),
                reader.IsDBNull(7) ? "In Progress" : "Submitted"));
        }
        return new PortalQuizReportDto(quiz, attempts);
    }

    private async Task FinalizeClosedScheduleIfNeededAsync(int quizId)
    {
        const string sql = "SELECT Status,ScheduledEndAt FROM dbo.PortalQuizzes WHERE QuizId=@quizId AND IsArchived=0 AND IsScheduleArchived=0";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return;
        var status = reader.GetString(0);
        var endedByTimer = !reader.IsDBNull(1) && DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc) <= DateTime.UtcNow;
        if (status.Equals("Ended", StringComparison.OrdinalIgnoreCase) || endedByTimer)
            await FinalizeScheduleAttemptsAsync(quizId, endedByTimer ? "TimerExpiry" : "ManualClosure");
    }

    private async Task FinalizeScheduleAttemptsAsync(int quizId, string closureReason)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            const string sql = @"SELECT a.AttemptId,a.AnswersJson,q.QuestionsJson
FROM dbo.PortalQuizAttempts a WITH (UPDLOCK,HOLDLOCK)
INNER JOIN dbo.PortalQuizzes q ON q.QuizId=a.QuizId
WHERE a.QuizId=@quizId AND a.HasStarted=1 AND a.SubmittedAt IS NULL AND a.IsBlacklisted=0";
            var pending = new List<(long AttemptId, List<List<int>> Answers, string QuestionsJson)>();
            await using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var answers = reader.IsDBNull(1) ? [] : JsonSerializer.Deserialize<List<List<int>>>(reader.GetString(1), JsonOptions) ?? [];
                    pending.Add((reader.GetInt64(0), answers, reader.GetString(2)));
                }
            }
            var submittedAt = DateTime.UtcNow;
            foreach (var attempt in pending)
            {
                var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(attempt.QuestionsJson, JsonOptions) ?? [];
                await using var update = new SqlCommand(@"UPDATE dbo.PortalQuizAttempts SET Score=@score,SubmittedAt=@submittedAt,SubmissionReason=@submissionReason
WHERE AttemptId=@attemptId AND SubmittedAt IS NULL AND IsBlacklisted=0", connection, transaction);
                update.Parameters.Add(new SqlParameter("@score", SqlDbType.Int) { Value = CalculateScore(questions, attempt.Answers) });
                update.Parameters.Add(new SqlParameter("@submittedAt", SqlDbType.DateTime2) { Value = submittedAt });
                update.Parameters.Add(new SqlParameter("@submissionReason", SqlDbType.NVarChar, 40) { Value = closureReason });
                update.Parameters.Add(new SqlParameter("@attemptId", SqlDbType.BigInt) { Value = attempt.AttemptId });
                await update.ExecuteNonQueryAsync();
            }
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task SetResultsPublishedAsync(int quizId, string accountId, long loginHistoryId, bool published)
    {
        _ = await RequireFacultyAsync(accountId, loginHistoryId);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("UPDATE dbo.PortalQuizzes SET IsResultsPublished=@published WHERE QuizId=@quizId AND IsArchived=0 AND IsScheduleArchived=0 AND (Status='Ended' OR ScheduledEndAt<=SYSUTCDATETIME())", connection);
        command.Parameters.Add(new SqlParameter("@published", SqlDbType.Bit) { Value = published });
        command.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        if (await command.ExecuteNonQueryAsync() == 1) return;
        await using var exists = new SqlCommand("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.PortalQuizzes WHERE QuizId=@quizId AND IsArchived=0 AND IsScheduleArchived=0) THEN 1 ELSE 0 END", connection);
        exists.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        if (Convert.ToInt32(await exists.ExecuteScalarAsync()) == 0) throw new KeyNotFoundException("Quiz not found.");
        throw new InvalidOperationException("Results can be published only after the quiz is closed.");
    }

    public async Task<StudentPortalQuizResultDto> GetStudentResultAsync(string quizKey, string name, string usn)
    {
        if (string.IsNullOrWhiteSpace(quizKey) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(usn))
            throw new ArgumentException("Enter your name, USN, and quiz key.");

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        const string sql = @"SELECT q.QuizId,q.Title,q.ScheduledStartAt,q.ScheduledEndAt,q.MaximumScore,q.IsResultsPublished
FROM dbo.PortalQuizzes q WHERE q.QuizKey=@key AND q.IsArchived=0 AND q.IsScheduleArchived=0;
;WITH LatestResults AS
(
    SELECT Usn,Score,ROW_NUMBER() OVER(PARTITION BY Usn ORDER BY StartedAt DESC,AttemptId DESC) AS AttemptRank
    FROM dbo.PortalQuizAttempts
    WHERE QuizId=(SELECT QuizId FROM dbo.PortalQuizzes WHERE QuizKey=@key AND IsArchived=0 AND IsScheduleArchived=0) AND SubmittedAt IS NOT NULL AND IsBlacklisted=0 AND WasViolated=0
)
SELECT COUNT(1),COALESCE(MAX(Score),0),COALESCE(MIN(Score),0),COALESCE(AVG(CAST(Score AS DECIMAL(10,2))),0) FROM LatestResults WHERE AttemptRank=1;
SELECT TOP (1) Score FROM dbo.PortalQuizAttempts WHERE QuizId=(SELECT QuizId FROM dbo.PortalQuizzes WHERE QuizKey=@key AND IsArchived=0 AND IsScheduleArchived=0) AND Usn=@usn AND LOWER(LTRIM(RTRIM(Name)))=LOWER(LTRIM(RTRIM(@name))) AND SubmittedAt IS NOT NULL AND IsBlacklisted=0 AND WasViolated=0 ORDER BY StartedAt DESC,AttemptId DESC;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar, 12) { Value = quizKey.Trim().ToUpperInvariant() });
        command.Parameters.Add(new SqlParameter("@usn", SqlDbType.NVarChar, 30) { Value = usn.Trim().ToUpperInvariant() });
        command.Parameters.Add(new SqlParameter("@name", SqlDbType.NVarChar, 150) { Value = name.Trim() });
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) throw new KeyNotFoundException("No quiz was found for that quiz key.");
        var quizId = reader.GetInt32(0);
        var title = reader.GetString(1);
        var starts = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc);
        var ends = DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc);
        var maxScore = reader.GetInt32(4);
        var published = reader.GetBoolean(5);
        if (!published) throw new InvalidOperationException("Results have not been published by the faculty yet.");
        if (!await reader.NextResultAsync() || !await reader.ReadAsync()) throw new InvalidOperationException("Could not load quiz results.");
        var total = reader.GetInt32(0);
        var highest = reader.GetInt32(1);
        var lowest = reader.GetInt32(2);
        var average = Convert.ToDecimal(reader.GetValue(3));
        if (!await reader.NextResultAsync() || !await reader.ReadAsync()) throw new KeyNotFoundException("No submitted result matched the provided name and USN.");
        var score = reader.GetInt32(0);
        await reader.CloseAsync();
        const string rankSql = @";WITH LatestResults AS
(
    SELECT Usn,Score,ROW_NUMBER() OVER(PARTITION BY Usn ORDER BY StartedAt DESC,AttemptId DESC) AS AttemptRank
    FROM dbo.PortalQuizAttempts WHERE QuizId=@quizId AND SubmittedAt IS NOT NULL AND IsBlacklisted=0 AND WasViolated=0
)
SELECT COUNT(DISTINCT Usn)+1 FROM LatestResults WHERE AttemptRank=1 AND Score>@score";
        await using var rankCommand = new SqlCommand(rankSql, connection);
        rankCommand.Parameters.Add(new SqlParameter("@quizId", SqlDbType.Int) { Value = quizId });
        rankCommand.Parameters.Add(new SqlParameter("@score", SqlDbType.Int) { Value = score });
        var rank = Convert.ToInt32(await rankCommand.ExecuteScalarAsync());
        return new StudentPortalQuizResultDto(title, starts, ends, total, highest, lowest, average, maxScore, score, rank);
    }

    private async Task<string> GenerateKeyAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var key = Random.Shared.Next(100000, 1000000).ToString();
            await using var command = new SqlCommand("SELECT COUNT(1) FROM dbo.PortalQuizzes WHERE QuizKey=@key", connection);
            command.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar, 12) { Value = key });
            if (Convert.ToInt32(await command.ExecuteScalarAsync()) == 0) return key;
        }
        throw new InvalidOperationException("Unable to create a unique quiz key. Please try again.");
    }

    private async Task<string> ValidateRequestedKeyAsync(string quizKey)
    {
        var key = quizKey.Trim();
        if (key.Length != 6 || key.Any(character => !char.IsAsciiDigit(character)))
            throw new ArgumentException("Quiz keys must contain exactly six digits.");
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT COUNT(1) FROM dbo.PortalQuizzes WHERE QuizKey=@key", connection);
        command.Parameters.Add(new SqlParameter("@key", SqlDbType.NVarChar, 12) { Value = key });
        if (Convert.ToInt32(await command.ExecuteScalarAsync()) > 0) throw new ArgumentException("That quiz key is already in use. Generate a new key.");
        return key;
    }

    private async Task<string> RequireFacultyAsync(string accountId, long loginHistoryId)
    {
        if (coordinatorSessions.IsCoordinatorAccount(accountId))
        {
            if (coordinatorSessions.IsActive(accountId, loginHistoryId)) return "Quiz Coordinator";
            throw new UnauthorizedAccessException("Quiz Coordinator sign-in has expired. Sign in again.");
        }
        const string sql = @"SELECT a.Name FROM dbo.LoginHistory lh
INNER JOIN dbo.Accounts a ON a.AccountId=lh.AccountId
INNER JOIN dbo.Roles r ON r.RoleId=a.RoleId
WHERE lh.LoginHistoryId=@loginHistoryId AND a.AccountId=@accountId AND lh.LoggedOutAt IS NULL
AND a.Status='Active' AND r.RoleName IN ('Trainer','HOD','Admin')";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@loginHistoryId", SqlDbType.BigInt) { Value = loginHistoryId });
        command.Parameters.Add(new SqlParameter("@accountId", SqlDbType.VarChar, 30) { Value = accountId.Trim() });
        var name = await command.ExecuteScalarAsync();
        return name as string ?? throw new UnauthorizedAccessException("Sign in with an active faculty account to manage quizzes.");
    }

    private static void Validate(CreatePortalQuizDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.CreatedByAccountId) || dto.LoginHistoryId <= 0 || string.IsNullOrWhiteSpace(dto.TargetAudience))
            throw new ArgumentException("Quiz title, faculty name, and target audience are required.");
        if (dto.ScheduledEndAt <= dto.ScheduledStartAt) throw new ArgumentException("Quiz end time must be after its start time.");
        if (dto.DurationMinutes is < 1 or > 300) throw new ArgumentException("Quiz duration must be between 1 and 300 minutes.");
        if (dto.Questions is null || dto.Questions.Count == 0) throw new ArgumentException("Add at least one question.");
        ValidateQuestions(dto.Questions);
    }

    private static void ValidateQuestions(List<QuizQuestionDto> questions)
    {
        foreach (var question in questions)
        {
            if (string.IsNullOrWhiteSpace(question.QuestionText) || question.Options.Count < 2 || question.Options.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Each question needs text and at least two non-empty options.");
            if (question.Images?.Any(image => !IsValidQuestionImage(image)) == true)
                throw new ArgumentException("Question images must be valid base64 image data URLs.");
            if (question.Marks < 1 || question.AnswerTimeSeconds < 5) throw new ArgumentException("Each question needs positive marks and at least five seconds.");
            var correct = question.QuestionType.Equals("Multiple Choice", StringComparison.OrdinalIgnoreCase)
                ? question.CorrectOptionIndexes
                : question.CorrectOptionIndex is null ? [] : [question.CorrectOptionIndex.Value];
            if (correct.Count == 0 || correct.Any(index => index < 0 || index >= question.Options.Count))
                throw new ArgumentException("Select a valid correct answer for every question.");
        }
    }

    private static bool IsValidQuestionImage(string? image)
    {
        if (string.IsNullOrWhiteSpace(image)) return false;
        var comma = image.IndexOf(',');
        if (comma < 0 || !image[..comma].EndsWith(";base64", StringComparison.OrdinalIgnoreCase)) return false;
        var header = image[..comma];
        if (!header.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return false;
        var payload = image.AsSpan(comma + 1);
        if (payload.IsEmpty) return false;
        foreach (var character in payload)
            if (!(char.IsAsciiLetterOrDigit(character) || character is '+' or '/' or '=')) return false;
        return true;
    }
}
