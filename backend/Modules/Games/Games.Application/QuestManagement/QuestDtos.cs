using Games.Application.QuizManagement;
using Games.Domain.Quests;

namespace Games.Application.QuestManagement;

public sealed record SaveQuestDto(string? Name, string? Description);

public sealed record SaveStartingQuizDto(
    double? Latitude, double? Longitude, IReadOnlyList<QuizQuestionInputDto>? Questions);

public sealed record SaveQuestLocationStepDto(
    double Latitude, double Longitude, string? Task, string? TextClue, Guid? PhotoId);

public sealed record ReorderQuestStepsDto(IReadOnlyList<Guid> StepIds);

public sealed record QuestSummaryDto(Guid Id, string Name, string Description, QuestStatus Status);

public sealed record QuestDetailDto(
    Guid Id, string Name, string Description, QuestStatus Status, string? ReturnReason,
    QuestStartingQuizDto? StartingQuiz, IReadOnlyList<QuestLocationStepDto> Steps);

public sealed record QuestStartingQuizDto(
    double? Latitude, double? Longitude, IReadOnlyList<QuizQuestionDto> Questions);

public sealed record QuestLocationStepDto(
    Guid Id, int Position, double Latitude, double Longitude, string Task, string? TextClue, Guid? PhotoId);
