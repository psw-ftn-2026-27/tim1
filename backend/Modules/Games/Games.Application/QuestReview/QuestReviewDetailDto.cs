using Games.Application.QuestManagement;
using Games.Domain.Quests;

namespace Games.Application.QuestReview;

public sealed record QuestReviewDetailDto(
    Guid Id, string Name, string Description, int XpReward, Guid AuthorId, QuestStatus Status,
    DateTime? PublishedAt, string? ReturnReason, QuestStartingQuizDto? StartingQuiz,
    IReadOnlyList<QuestLocationStepDto> Steps);
