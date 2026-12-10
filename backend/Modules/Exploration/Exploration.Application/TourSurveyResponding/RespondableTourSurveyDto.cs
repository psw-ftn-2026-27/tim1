namespace Exploration.Application.TourSurveyResponding;

public sealed record RespondableTourSurveyDto(Guid Id, string Name, string Description, TourSurveyResponseDto? Response);
