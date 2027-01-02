namespace TrainingAndAssessmentWebAPI.Models;

public sealed record DashboardSummaryDto(
    int TotalTrainings,
    int ActiveTrainings,
    int ClosedTrainings,
    int TotalStudents,
    int ActiveStudents,
    int TotalTrainers,
    int ActiveTrainers,
    int TotalBatches,
    int ActiveBatches,
    int TotalReports,
    int TotalAnnouncements,
    int TotalFeedbacks);

public sealed record AccountDto(
    string AccountId,
    string Role,
    string Name,
    string DepartmentOrBatch,
    string Email,
    string ContactNo,
    string Status,
    DateTime? LastLoginAt,
    string? Usn = null,
    string? CurrentSemester = null,
    string? Qualification = null,
    string? Designation = null,
    string? TeachingExperience = null,
    string? IndustryExperience = null,
    string? TotalExperience = null);

public sealed record UpdateAccountFullDto(
    string? AccountId = null,
    string Role = "",
    string Name = "",
    string DepartmentOrBatch = "",
    string Email = "",
    string ContactNo = "",
    string Status = "Active",
    string? Password = null,
    string? Usn = null,
    string? CurrentSemester = null,
    string? Qualification = null,
    string? Designation = null,
    string? TeachingExperience = null,
    string? IndustryExperience = null,
    string? TotalExperience = null);

public sealed record CreateAccountDto(
    string? AccountId,
    string Role,
    string Name,
    string DepartmentOrBatch,
    string Email,
    string ContactNo,
    string? Password = null,
    string? Usn = null,
    string? CurrentSemester = null,
    string? Qualification = null,
    string? Designation = null,
    string? TeachingExperience = null,
    string? IndustryExperience = null,
    string? TotalExperience = null);

public sealed record StudentDto(
    int StudentId,
    string Usn,
    string Name,
    string CurrentSemester,
    string EmailId,
    string ContactNo,
    string Status,
    string Batches);

public sealed record TrainerDto(
    int TrainerId,
    string Name,
    string Qualification,
    string Designation,
    string TeachingExperience,
    string IndustryExperience,
    string TotalExperience,
    string EmailId,
    string ContactNo,
    bool IsActive,
    string Department);

public sealed record TrainingProgramDto(
    int TrainingId,
    string TrainingType,
    string Objectives,
    string Outcome,
    string TargetAudience,
    string AcademicYear,
    string Duration,
    string Mode,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    string Trainers,
    string Batches);

public sealed record BatchDto(
    int BatchId,
    string BatchCode,
    string BatchName,
    string TrainingProgram,
    int Strength,
    bool IsActive,
    string Students,
    string Department);

public sealed record AnnouncementDto(
    string AnnouncementId,
    string Subject,
    string Message,
    string PublishedBy,
    string PublishedTo,
    DateTime PublishedAt);

public sealed record SaveAnnouncementDto(
    string TrainingProgram,
    List<string> Batches,
    string Subject,
    string Message,
    string PublishedBy);

public sealed record FeedbackFormDto(
    string FeedbackId,
    string Program,
    string Batch,
    DateTime PublishedAt,
    DateTime DeadlineAt,
    int Assigned,
    int Submitted,
    int NotSubmitted,
    string Rating,
    string? Suggestions);

public sealed record SaveFeedbackQuestionDto(int QuestionNo, string QuestionText, List<string> Options);
public sealed record SaveFeedbackFormDto(
    string Program,
    string Batch,
    string SessionId,
    DateTime DeadlineAt,
    string? Suggestions,
    List<SaveFeedbackQuestionDto> Questions);
public sealed record AvailableFeedbackDto(
    string FeedbackId,
    string Program,
    string Batch,
    string SessionId,
    string SessionName,
    DateTime PublishedAt,
    DateTime DeadlineAt,
    bool Submitted,
    List<SaveFeedbackQuestionDto> Questions);
public sealed record SubmitFeedbackResponseDto(int QuestionNo, string SelectedOption);
public sealed record SubmitFeedbackDto(int StudentId, string? Suggestions, List<SubmitFeedbackResponseDto> Responses);

public sealed record LoginHistoryDto(
    long LoginHistoryId,
    string AccountType,
    string Name,
    DateTime LastLoggedIn,
    DateTime? LastLoggedOut,
    int StayOnPortalMinutes,
    int TotalStayOnPortalMinutes);

public sealed record ReportDto(
    int ReportId,
    string ReportTitle,
    string Description,
    DateTime UpdatedAt);

public sealed record SaveTrainingProgramDto(
    string TrainingType,
    string Objectives,
    string Outcome,
    string TargetAudience,
    string AcademicYear,
    string Duration,
    string Mode,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    List<int>? TrainerIds = null,
    List<int>? BatchIds = null,
    string? CreatedByAccountId = null,
    string? Department = null);

public sealed record PortalSessionDto(
    string SessionId,
    string SessionName,
    string TrainingProgram,
    string Status,
    List<string> Batches,
    List<string> Assessments,
    string BatchSchedulesJson,
    string BatchAccessControlJson);

public sealed record SavePortalSessionDto(
    string SessionId,
    string SessionName,
    string TrainingProgram,
    string Status,
    List<string>? Batches,
    List<string>? Assessments,
    string? BatchSchedulesJson = null,
    string? BatchAccessControlJson = null);

public sealed record SaveStudentDto(
    string Usn,
    string Name,
    string CurrentSemester,
    string EmailId,
    string ContactNo,
    string Status);

public sealed record LoginRequestDto(string Role, string Username, string Password);
public sealed record LogoutRequestDto(long LoginHistoryId, string? AccountId = null);
public sealed record ChangePasswordRequestDto(string AccountId, string CurrentPassword, string NewPassword);
public sealed record AdminResetPasswordRequestDto(string NewPassword);
public sealed record SendOtpRequestDto(string Email);
public sealed record VerifyOtpRequestDto(string Email, string Otp);
public sealed record ResetPasswordOtpRequestDto(string Email, string ResetToken, string NewPassword);
public sealed record CompleteStudentProfileDto(string AccountId, string CurrentPassword, string Email, string NewPassword);

public sealed record AssessmentBatchAccessRequestDto(string[] Batches);
public sealed record AssessmentBatchGrantDto(string AssessmentId, string Batch, string TrainingProgram, DateTime GrantedAt);

public sealed record StudentAssessmentDto(
    string AssessmentId,
    string Title,
    string Description,
    string AssessmentType,
    string Status,
    string? MaxScore,
    DateTime? PublishedAt,
    string TrainingProgram,
    bool CanAttempt,
    bool Attempted,
    string? Score,
    DateTime? SubmittedAt);

public sealed record SaveAssessmentSubmissionDto(int StudentId, string Score);
public sealed record AssessmentSubmissionDto(
    long SubmissionId,
    string AssessmentId,
    int StudentId,
    string Usn,
    string StudentName,
    string Batch,
    string SubmissionStatus,
    DateTime? SubmittedAt,
    string? Score);
public sealed record AuthenticatedUserDto(
    string AccountId,
    string Role,
    int? StudentId,
    string Name,
    string Email,
    string? Usn,
    string? CurrentSemester,
    string DepartmentOrBatch,
    bool MustUpdateProfile = false,
    long LoginHistoryId = 0);

public sealed record SaveBatchDto(
    string BatchCode,
    string BatchName,
    int TrainingId,
    bool IsActive = true);
public sealed record MoveStudentToBatchDto(string BatchName);

public sealed record SessionNotesDto(string SessionId, string ContentHtml, DateTime? UpdatedAt);

public sealed record SaveSessionNotesDto(string ContentHtml);

public sealed record SessionQuizQuestionDto(
    string QuestionLabel,
    string QuestionText,
    List<string> Options,
    int AnswerTimeSeconds,
    int Marks,
    int? CorrectOptionIndex,
    string QuestionType,
    List<int> CorrectOptionIndexes);

public sealed record ProgrammingTestCaseDto(string TestCaseId, string Input, string Output);
public sealed record ProgrammingExerciseDto(string ItemLabel, string Question, string StarterCode, List<ProgrammingTestCaseDto> TestCases);
public sealed record DescriptiveQuestionDto(
    string QuestionLabel,
    string AnswerLabel,
    string QuestionText,
    string AnswerText,
    string? TestAnswerText);
public sealed record DescriptiveAssignmentDto(string ItemLabel, List<DescriptiveQuestionDto> Questions);
public sealed record ExecuteProgramDto(string Language, string Code, List<ProgrammingTestCaseDto> TestCases);
public sealed record SubmitProgramDto(
    string SessionId,
    string ItemLabel,
    string Language,
    string Code,
    List<ProgrammingTestCaseDto> TestCases,
    int? StudentId = null,
    string? Usn = null,
    string? StudentName = null);
public sealed record StartInteractiveProgramDto(string Language, string Code);
public sealed record InteractiveProgramInputDto(string Input);
public sealed record InteractiveProgramResponseDto(string? SessionId, string Output, string Error, bool IsRunning);
public sealed record ExecutionResultDto(string TestCaseId, string Input, string ExpectedOutput, string ActualOutput, string Status);
public sealed record ProgramExecutionResponseDto(string? CompileError, List<ExecutionResultDto> Results);
public sealed record DescriptiveSubmissionDto(
    string SessionId, string ItemLabel, int StudentId, string Usn, string Name,
    string SubmittedAt, string QuestionText, string ReferenceAnswer, string StudentAnswer,
    double AiScore, double AiMaxScore, string AiFeedback);
public sealed record SessionSubmissionDto(
    string Assessment, string ItemLabel, int StudentId, string Usn, string StudentName,
    string Status, DateTime SubmittedAt, string Score);
public sealed record SessionPerformanceSnapshotDto(
    string SessionId, string PerformanceRowsJson, string? AiAnalysisJson, DateTime UpdatedAt);
public sealed record SaveSessionPerformanceSnapshotDto(string PerformanceRowsJson, string? AiAnalysisJson);
public sealed record KonnectQuizModeDto(string SessionId, string Mode);
public sealed record SubmitNormalKonnectQuizDto(int StudentId, string Usn, string StudentName, List<int?> Answers);
public sealed record NormalKonnectQuizSubmissionDto(long SubmissionId, string SessionId, int StudentId, string Usn,
    string StudentName, int Score, int MaxScore, DateTime SubmittedAt, List<int?> Answers);
public sealed record FollowUpQuizSubmissionDto(long SubmissionId, string SessionId, int StudentId, string Usn,
    string StudentName, int Score, int MaxScore, DateTime SubmittedAt, List<int?> Answers);

public sealed record FeedbackSubmissionRowDto(
    long SlNo,
    string Usn,
    string Name,
    string Attendance,
    string FeedbackStatus,
    string Considered,
    Dictionary<string, string> Responses,
    string SubmittedDateTime);

public sealed record SessionAttendanceRecordDto(int StudentId, bool Present, bool Absent, string? Remarks);
public sealed record SaveSessionAttendanceDto(string SessionId, string Batch, string RecordedAt, List<SessionAttendanceRecordDto> Records);
public sealed record TrainingAttendanceSessionDto(string SessionId, string SessionName);
public sealed record TrainingAttendanceRowDto(
    int StudentId,
    string Name,
    string Usn,
    string Batch,
    Dictionary<string, string> Sessions,
    int TotalConducted,
    int TotalAttended,
    double TotalAttendancePercentage);
public sealed record TrainingAttendanceReportDto(
    int TrainingId,
    string TrainingName,
    List<TrainingAttendanceSessionDto> Sessions,
    List<TrainingAttendanceRowDto> Students);
public sealed record AiGenerateRequestDto(string Prompt);
public sealed record AiGenerateResponseDto(string Response, string Model);
