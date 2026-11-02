-- Enable every student-facing session component for every active batch
-- attached to the DSA-S2 and DSA-S3 training program.
-- Safe to rerun; only these two session rows are updated.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.TrainingSessions', N'U') IS NULL
        THROW 51000, 'TrainingSessions table was not found.', 1;
    IF OBJECT_ID(N'dbo.Batches', N'U') IS NULL
        THROW 51001, 'Batches table was not found.', 1;

    UPDATE ts
    SET
        BatchesJson = accessData.BatchesJson,
        BatchAccessControlJson = accessData.BatchAccessControlJson
    FROM dbo.TrainingSessions AS ts
    CROSS APPLY
    (
        SELECT
            BatchesJson = N'[' + COALESCE(STRING_AGG(
                CONVERT(NVARCHAR(MAX), N'"' + STRING_ESCAPE(b.BatchName, 'json') + N'"'), N','), N'') + N']',
            BatchAccessControlJson = N'{' + COALESCE(STRING_AGG(
                CONVERT(NVARCHAR(MAX),
                    N'"' + STRING_ESCAPE(b.BatchName, 'json') + N'":{' +
                    N'"Theory / Session Notes":true,' +
                    N'"Konnect Quiz":true,' +
                    N'"Follow-Up Quiz":true,' +
                    N'"Programming Exercises":true,' +
                    N'"Descriptive Assignments":true,' +
                    N'"Programming Assignments":true,' +
                    N'"Attendance":true,' +
                    N'"Submissions/Results":true,' +
                    N'"Performance Analysis":true' + N'}'), N','), N'') + N'}'
        FROM dbo.Batches AS b
        WHERE b.TrainingId = ts.TrainingId
          AND b.IsActive = 1
    ) AS accessData
    WHERE ts.SessionId IN ('DSA-S2', 'DSA-S3');

    IF @@ROWCOUNT <> 2
        THROW 51002, 'Expected to update both DSA-S2 and DSA-S3 session rows.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Verify each session now lists its active batches and grants every component.
SELECT SessionId, BatchesJson, BatchAccessControlJson
FROM dbo.TrainingSessions
WHERE SessionId IN ('DSA-S2', 'DSA-S3')
ORDER BY SessionId;
