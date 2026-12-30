using Games.Application.QuestManagement;
using Games.Domain.Quests;

namespace Games.Application.QuestReview;

// AuthorName comes from Identity; the read repository leaves it empty and the queries class fills it in.
public sealed record QuestReviewDetailDto(
    Guid Id, string Name, string Description, int XpReward, Guid AuthorId, string AuthorName, QuestStatus Status,
    DateTime? PublishedAt, string? ReturnReason, QuestStartingQuizDto? StartingQuiz,
    IReadOnlyList<QuestLocationStepDto> Steps);
