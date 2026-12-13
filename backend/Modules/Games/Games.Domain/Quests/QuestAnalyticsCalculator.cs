using Games.Domain.QuestAttempts;

namespace Games.Domain.Quests;

public sealed class QuestAnalyticsCalculator
{
    public QuestAnalytics Calculate(Quest quest, IReadOnlyList<QuestAttempt> attempts)
    {
        var started = attempts.Count(attempt => attempt.StartedAt != default);
        var completed = attempts.Where(attempt => attempt.Status == QuestAttemptStatus.Completed).ToArray();
        var active = attempts.Count(attempt => attempt.Status == QuestAttemptStatus.Active);

        var durations = completed
            .Where(attempt => attempt.StartedAt != default && attempt.CompletedAt.HasValue)
            .Select(attempt => (attempt.CompletedAt!.Value - attempt.StartedAt).TotalSeconds)
            .Order()
            .ToArray();

        var abandonmentCounts = attempts
            .Where(attempt => attempt.Status == QuestAttemptStatus.Abandoned)
            .Select(attempt => attempt.Steps.SingleOrDefault(step => step.Id == attempt.FirstUnsolvedStepId))
            .OfType<QuestAttemptStep>()
            .GroupBy(step => (step.Kind, step.ContentId))
            .ToDictionary(group => group.Key, group => group.Count());

        var averages = attempts.SelectMany(attempt => attempt.Steps)
            .Where(step => step.UnlockedAt.HasValue && step.CompletedAt.HasValue)
            .GroupBy(step => (step.Kind, step.ContentId))
            .ToDictionary(group => group.Key,
                group => group.Average(step => (step.CompletedAt!.Value - step.UnlockedAt!.Value).TotalSeconds));

        var route = quest.Steps
            .Select(step => (Kind: QuestAttemptStepKind.Location, ContentId: step.ChallengeId))
            .Prepend((Kind: QuestAttemptStepKind.Quiz, ContentId: quest.QuizId!.Value));

        var steps = route.Select((step, position) => new QuestStepAnalytics(
            step.Kind, step.ContentId, position, abandonmentCounts.GetValueOrDefault(step),
            averages.TryGetValue(step, out var average) ? average : null)).ToArray();

        return new QuestAnalytics(started, active, started == 0 ? null : completed.Length * 100d / started,
            Median(durations), MostAbandoned(steps), steps);
    }

    private static IReadOnlyList<QuestStepAnalytics> MostAbandoned(QuestStepAnalytics[] steps)
    {
        var max = steps.Max(step => step.AbandonmentCount);
        return max == 0 ? [] : steps.Where(step => step.AbandonmentCount == max).ToArray();
    }

    private static double? Median(double[] sortedDurations)
    {
        if (sortedDurations.Length == 0)
        {
            return null;
        }

        var middle = sortedDurations.Length / 2;
        return sortedDurations.Length % 2 == 1
            ? sortedDurations[middle]
            : (sortedDurations[middle - 1] + sortedDurations[middle]) / 2;
    }
}

public sealed record QuestAnalytics(
    int StartedAttempts,
    int ActiveAttempts,
    double? CompletionRatePercent,
    double? MedianDurationSeconds,
    IReadOnlyList<QuestStepAnalytics> MostAbandonedSteps,
    IReadOnlyList<QuestStepAnalytics> Steps);

public sealed record QuestStepAnalytics(
    QuestAttemptStepKind Kind,
    Guid ContentId,
    int Position,
    int AbandonmentCount,
    double? AverageDurationSeconds);
