using Shared.Domain;

namespace Exploration.Domain.TourReviews;

/// <summary>
/// One tourist's review of one tour. The tour and the tourist are known by ID only, and so
/// are the images. A review is written and changed only through <see cref="TourReviewWriter"/>,
/// which checks that the tourist has earned the right to review the tour.
/// </summary>
public sealed class TourReview : AggregateRoot
{
    public Guid TouristId { get; private set; }
    public Guid TourId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; }
    public List<Guid> ImageIds { get; private set; }
    // How much of the tour the tourist had walked when the review was written, from 0 to 100.
    public double CompletionPercentage { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime LastModifiedAt { get; private set; }

    private TourReview()
    {
        Comment = null!;
        ImageIds = null!;
    }

    internal TourReview(Guid touristId, Guid tourId, TourReviewContent content, double completionPercentage, DateTime now)
        : base(Guid.NewGuid())
    {
        TouristId = touristId;
        TourId = tourId;
        Rating = content.Rating;
        Comment = content.Comment;
        ImageIds = [.. content.ImageIds];
        CompletionPercentage = completionPercentage;
        CreatedAt = now;
        LastModifiedAt = now;
    }

    // Returns the images the review no longer shows, so the caller can detach them.
    internal List<Guid> Update(TourReviewContent content, DateTime now)
    {
        var removedImageIds = ImageIds.Except(content.ImageIds).ToList();

        Rating = content.Rating;
        Comment = content.Comment;
        ImageIds = [.. content.ImageIds];
        LastModifiedAt = now;

        return removedImageIds;
    }
}
