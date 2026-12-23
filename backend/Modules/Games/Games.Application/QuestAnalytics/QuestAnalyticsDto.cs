using Games.Domain.QuestAttempts;

namespace Games.Application.QuestAnalytics;

public sealed record QuestAnalyticsDto(
    Guid QuestId,
    int StartedAttemptsCount,
    int ActiveAttemptsCount,
    double? CompletionRatePercent,
    double? MedianDurationSeconds,
    IReadOnlyList<QuestStepAbandonmentDto> MostAbandonedSteps,
    IReadOnlyList<QuestStepAverageDto> StepAverages);

public sealed record QuestStepAbandonmentDto(
    QuestAttemptStepKind StepType,
    Guid ContentId,
    int Position,
    string StepLabel,
    int AbandonmentCount);

public sealed record QuestStepAverageDto(
    QuestAttemptStepKind StepType,
    Guid ContentId,
    int Position,
    string StepLabel,
    double? AverageDurationSeconds);
