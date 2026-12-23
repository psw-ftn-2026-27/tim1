namespace Exploration.Application.TourReviewing;

public sealed record TourReviewDto(
    Guid Id,
    Guid TourId,
    int Rating,
    string Comment,
    List<Guid> ImageIds,
    double CompletionPercentage,
    DateTime CreatedAt,
    DateTime LastModifiedAt);
