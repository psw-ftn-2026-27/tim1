using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourReviews;

/// <summary>
/// One tourist's review of one tour. The tour and the tourist are known by ID only.
/// A review is written only through <see cref="TourReviewWriter"/>, which checks that the
/// tourist has earned the right to review the tour.
/// </summary>
public sealed class TourReview : AggregateRoot
{
    public const int MinimumRating = 1;
    public const int MaximumRating = 5;

    public Guid TouristId { get; private set; }
    public Guid TourId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; }
    // How much of the tour the tourist had walked when the review was written, from 0 to 100.
    public double CompletionPercentage { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime LastModifiedAt { get; private set; }

    private TourReview()
    {
        Comment = null!;
    }

    internal TourReview(Guid touristId, Guid tourId, int rating, string comment, double completionPercentage, DateTime now)
        : base(Guid.NewGuid())
    {
        if (rating < MinimumRating || rating > MaximumRating)
        {
            throw new DomainException($"A rating must be between {MinimumRating} and {MaximumRating}.");
        }
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("A review requires a comment.");
        }

        TouristId = touristId;
        TourId = tourId;
        Rating = rating;
        Comment = comment;
        CompletionPercentage = completionPercentage;
        CreatedAt = now;
        LastModifiedAt = now;
    }
}
