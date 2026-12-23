using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourSurveyResults;

/// <summary>One tourist's answer as the author sees it; the tourist stays anonymous.</summary>
public sealed record TourSurveyAnswerDto(List<TourDifficulty> Difficulties, List<string> Tags, CoordinateDto Location, TransportMode? Transport);
