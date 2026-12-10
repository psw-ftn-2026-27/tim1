namespace Exploration.Application.TourReviewing;

// AuthorName comes from Identity; the read repository leaves it empty and the queries class fills it in.
public sealed record TourReviewListItemDto(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    int Rating,
    string Comment,
    List<Guid> ImageIds,
    double CompletionPercentage,
    DateTime CreatedAt,
    DateTime LastModifiedAt);
