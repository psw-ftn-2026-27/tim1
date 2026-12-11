using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourSurveyResults;

public sealed record TourSuggestionDto(TourDifficulty Difficulty, List<string> Tags, CoordinateDto Location);
