using Exploration.Domain.TourReviews;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourReviewSeed
{
    public static readonly TourReview SecondExplorersSoldTrailReview;

    static TourReviewSeed()
    {
        SecondExplorersSoldTrailReview = new TourReviewWriter().Write(
            new TourReviewContent(4, "Lepa šetnja kroz stari deo grada.", [ImageSeed.SecondExplorersReviewPhoto.Id]),
            true,
            [TourExecutionSeed.SecondExplorersTwoThirdsSoldTrail],
            null,
            DateTime.UtcNow);
    }

    public static TourReview[] All => [SecondExplorersSoldTrailReview];
}
