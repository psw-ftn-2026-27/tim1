using Games.Domain.Quests;

namespace Games.Application.QuestManagement;

public sealed record QuestDetailDto(
    Guid Id, string Name, string Description, QuestStatus Status, string? ReturnReason,
    QuestStartingQuizDto? StartingQuiz, IReadOnlyList<QuestLocationStepDto> Steps);
