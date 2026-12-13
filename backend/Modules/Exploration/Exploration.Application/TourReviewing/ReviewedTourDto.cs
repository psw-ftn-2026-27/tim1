using Exploration.Domain.Tours;

namespace Exploration.Application.TourReviewing;

public sealed record ReviewedTourDto(
    Guid Id,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    List<string> Tags,
    double Length);
