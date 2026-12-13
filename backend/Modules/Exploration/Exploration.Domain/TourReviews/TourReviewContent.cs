using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourReviews;

/// <summary>
/// What a tourist writes in a review and may later change: the rating, the comment and the
/// images. It carries the rules of a valid review, so writing and changing a review check them once.
/// </summary>
public sealed record TourReviewContent
{
    public const int MinimumRating = 1;
    public const int MaximumRating = 5;

    public int Rating { get; }
    public string Comment { get; }
    public IReadOnlyList<Guid> ImageIds { get; }

    public TourReviewContent(int rating, string comment, IReadOnlyList<Guid> imageIds)
    {
        if (rating < MinimumRating || rating > MaximumRating)
        {
            throw new DomainException($"A rating must be between {MinimumRating} and {MaximumRating}.");
        }
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("A review requires a comment.");
        }
        if (imageIds.Distinct().Count() != imageIds.Count)
        {
            throw new DomainException("The same image cannot appear twice in a review.");
        }

        Rating = rating;
        Comment = comment;
        ImageIds = imageIds;
    }
}
