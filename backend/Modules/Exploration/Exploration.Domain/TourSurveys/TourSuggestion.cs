using Exploration.Domain.Tours;

namespace Exploration.Domain.TourSurveys;

/// <summary>What the answers of a survey suggest for a new tour: a difficulty, up to three tags and a location.</summary>
public sealed record TourSuggestion(TourDifficulty Difficulty, List<string> Tags, Coordinate Location);
