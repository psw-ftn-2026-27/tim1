using Games.Application.QuestAttempts;
using Games.Application.Quests;
using Games.Domain.Quests;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestAnalytics;

public sealed class QuestAnalyticsQueries
{
    private readonly IQuestRepository _quests;
    private readonly IQuestAttemptRepository _attempts;
    private readonly QuestAnalyticsCalculator _calculator;

    public QuestAnalyticsQueries(IQuestRepository quests, IQuestAttemptRepository attempts, QuestAnalyticsCalculator calculator)
    {
        _quests = quests;
        _attempts = attempts;
        _calculator = calculator;
    }

    public async Task<QuestAnalyticsDto?> GetAnalyticsAsync(Guid questId, Guid authorId)
    {
        var quest = await _quests.GetOwnedAsync(questId, authorId)
            ?? throw new NotFoundException("Quest not found.");
        if (quest.Status != QuestStatus.Published)
        {
            return null;
        }

        var attempts = await _attempts.GetForAnalyticsAsync(questId);
        var analytics = _calculator.Calculate(quest, attempts);
        return new QuestAnalyticsDto(quest.Id, analytics.StartedAttempts, analytics.ActiveAttempts,
            analytics.CompletionRatePercent, analytics.MedianDurationSeconds,
            analytics.MostAbandonedSteps.Select(step => new QuestStepAbandonmentDto(
                step.Kind, step.ContentId, step.Position, StepLabel(step), step.AbandonmentCount)).ToArray(),
            analytics.Steps.Select(step => new QuestStepAverageDto(
                step.Kind, step.ContentId, step.Position, StepLabel(step), step.AverageDurationSeconds)).ToArray());
    }

    private static string StepLabel(QuestStepAnalytics step) =>
        step.Position == 0 ? "Početni kviz" : $"Lokacijski korak {step.Position}";
}
