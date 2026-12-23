using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourSurveyResponding;

public sealed record TourSurveyResponseDto(List<TourDifficulty> Difficulties, List<string> Tags, CoordinateDto Location, TransportMode? Transport);
