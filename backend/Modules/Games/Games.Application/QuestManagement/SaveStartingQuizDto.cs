using Games.Application.QuizManagement;

namespace Games.Application.QuestManagement;

public sealed record SaveStartingQuizDto(
    double? Latitude, double? Longitude, IReadOnlyList<QuizQuestionInputDto>? Questions);
