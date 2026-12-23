using Games.Application.QuizManagement;

namespace Games.Application.QuestManagement;

public sealed record QuestStartingQuizDto(
    double? Latitude, double? Longitude, IReadOnlyList<QuizQuestionDto> Questions);
