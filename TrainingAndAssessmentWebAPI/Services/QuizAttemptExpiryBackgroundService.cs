namespace TrainingAndAssessmentWebAPI.Services;

public sealed class QuizAttemptExpiryBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<QuizAttemptExpiryBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var quizzes = scope.ServiceProvider.GetRequiredService<QuizPortalService>();
                await quizzes.FinalizeExpiredAttemptsAsync(cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not auto-submit expired quiz attempts. The next expiry check will retry.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
