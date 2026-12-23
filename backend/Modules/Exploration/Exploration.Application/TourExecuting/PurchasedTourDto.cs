using Exploration.Domain.Tours;

namespace Exploration.Application.TourExecuting;

public sealed record PurchasedTourDto(
    Guid Id,
    string Name,
    string Description,
    TourDifficulty Difficulty,
    Guid? ActiveExecutionId);
