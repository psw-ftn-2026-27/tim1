using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecuting;

// HasStoryCollection is true once the tourist has completed or abandoned the tour at least once.
public sealed record PurchasedTourDto(
    Guid Id,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    TourStatus Status,
    Guid? ActiveExecutionId,
    bool HasStoryCollection);
