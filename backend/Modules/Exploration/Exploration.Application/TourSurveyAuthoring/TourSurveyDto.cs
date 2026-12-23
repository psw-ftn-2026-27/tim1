using Exploration.Domain.TourSurveys;

namespace Exploration.Application.TourSurveyAuthoring;

public sealed record TourSurveyDto(Guid Id, string Name, string Description, TourSurveyStatus Status);
