using Games.Domain.QuestAttempts;

namespace Games.Application.QuestPlaying;

public sealed record PublishedQuestDto(Guid Id, string Name, string Description, double Latitude, double Longitude, int XpReward);

public sealed record QuestPlayStateDto(PublishedQuestDto Quest, QuestAttemptStateDto? Attempt);

public sealed record QuestAttemptStateDto(
    Guid Id, QuestAttemptStatus Status, DateTime StartedAt, DateTime? CompletedAt, DateTime? AbandonedAt,
    int? QuizExperiencePoints, int? AwardedExperiencePoints, QuestPlayQuestionDto? CurrentQuestion, QuestPlayLocationStepDto? CurrentLocationStep);

public sealed record QuestPlayQuestionDto(Guid Id, string Text, IReadOnlyList<string> Answers, int Number, int TotalCount);

public sealed record QuestPlayLocationStepDto(Guid Id, int Position, string Task, string? TextClue, Guid? PhotoId);

public sealed record SubmitQuestQuizAnswerDto(Guid QuestionId, int AnswerIndex);

public sealed record ConfirmQuestLocationDto(Guid StepId);
