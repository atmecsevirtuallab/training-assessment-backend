namespace TrainingAndAssessmentWebAPI.Models;

public sealed record QuizQuestionDto(
    string QuestionLabel,
    string QuestionText,
    List<string> Options,
    int AnswerTimeSeconds,
    int Marks,
    string QuestionType,
    int? CorrectOptionIndex,
    List<int> CorrectOptionIndexes,
    List<string>? Images = null);

public sealed record CreatePortalQuizDto(
    string Title,
    string CreatedByAccountId,
    long LoginHistoryId,
    string TargetAudience,
    DateTime ScheduledStartAt,
    DateTime ScheduledEndAt,
    int DurationMinutes,
    List<QuizQuestionDto> Questions,
    string? QuizKey = null,
    string? CreatedByName = null,
    string? ProtectionPassword = null);

public sealed record CreatePortalQuizDraftDto(
    string Title,
    string CreatedByAccountId,
    long LoginHistoryId,
    string TargetAudience,
    int DurationMinutes,
    List<QuizQuestionDto> Questions,
    string? CreatedByName = null,
    string? ProtectionPassword = null);

public sealed record SchedulePortalQuizDto(DateTime ScheduledStartAt, DateTime ScheduledEndAt, int DurationMinutes, string? QuizKey = null);
public sealed record UpdatePortalQuizDto(string Title, string CreatedBy, string TargetAudience, DateTime? ScheduledStartAt, DateTime? ScheduledEndAt, int DurationMinutes, List<QuizQuestionDto> Questions, int ScheduleId = 0, string? ProtectionPassword = null);
public sealed record PortalQuizEditDto(int QuizId, int ScheduleId, string Title, string CreatedBy, string TargetAudience, DateTime? ScheduledStartAt, DateTime? ScheduledEndAt, int DurationMinutes, List<QuizQuestionDto> Questions);

public sealed record PortalQuizListItemDto(
    int QuizId,
    int ScheduleId,
    string? QuizKey,
    string Title,
    string CreatedBy,
    DateTime CreatedAt,
    string TargetAudience,
    int UsageFrequency,
    DateTime? ScheduledStartAt,
    DateTime? ScheduledEndAt,
    int DurationMinutes,
    bool ResultsPublished,
    string Status,
    int AttemptCount,
    decimal AverageScore,
    int MaximumScore,
    bool HasProtectionPassword = false);

public sealed record SetPortalQuizProtectionPasswordDto(string Password);
public sealed record GetPortalQuizEditRequestDto(string ProtectionPassword, int ScheduleId = 0);

public sealed record JoinPortalQuizDto(string QuizKey, string Name, string Usn, string Semester, string Section, string Department = "");
public sealed record PortalQuizQuestionViewDto(string QuestionLabel, string QuestionText, List<string> Options, int AnswerTimeSeconds, int Marks, string QuestionType, List<string>? Images = null);
public sealed record PortalQuizAttemptDto(long AttemptId, int QuizId, string Title, string QuizKey, DateTime ScheduledEndAt, DateTime StartedAt, int DurationMinutes, List<PortalQuizQuestionViewDto> Questions, List<List<int>> Answers, string UserId = "", bool HasStarted = true);
public sealed record PortalQuizStartedAttemptDto(DateTime StartedAt);
public sealed record SubmitPortalQuizDto(List<List<int>> Answers, bool WasViolationSubmission = false, bool WasTimerSubmission = false);
public sealed record PortalQuizSubmissionConfirmationDto(string Message);
public sealed record PortalQuizReportRowDto(string Name, string Usn, string Department, string Semester, string Section, int Score, int MaximumScore, DateTime StartedAt, DateTime? SubmittedAt, string Status, int QuestionsAnswered, int TotalQuestions);
public sealed record PortalQuizReportDto(PortalQuizListItemDto Quiz, List<PortalQuizReportRowDto> Attempts);
public sealed record QuizResultsPublicationDto(bool Published);
public sealed record StudentQuizResultRequestDto(string QuizKey, string Name, string Usn);
public sealed record StudentPortalQuizResultDto(string Title, DateTime ScheduledStartAt, DateTime ScheduledEndAt, int TotalParticipants, int HighestScore, int LowestScore, decimal AverageScore, int MaximumScore, int YourScore, int YourPosition);
public sealed record PortalQuizAttemptProgressDto(List<List<int>> Answers);
public sealed record PortalQuizLiveParticipantDto(long AttemptId, string UserId, string Name, string Usn, string Department, string Semester, string Section, string Status, int QuestionsAnswered, int MaximumQuestions, string Remarks, bool CanReattempt);
