namespace Games.Domain.QuestAttempts;

public sealed record QuestQuizAnswer(
    Guid QuestionId, int AnswerIndex, int Position, bool IsCorrect, DateTime AnsweredAt);
