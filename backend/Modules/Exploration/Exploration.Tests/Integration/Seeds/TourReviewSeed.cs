using Exploration.Domain.TourReviews;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourReviewSeed
{
    public static readonly TourReview SecondExplorersSoldTrailReview;
    public static readonly TourReview ExplorersEarlierSoldTrailReview;

    static TourReviewSeed()
    {
        SecondExplorersSoldTrailReview = new TourReviewWriter().Write(
            new TourReviewContent(4, "Lepa šetnja kroz stari deo grada.", [ImageSeed.SecondExplorersReviewPhoto.Id]),
            true,
            [TourExecutionSeed.SecondExplorersTwoThirdsSoldTrail],
            null,
            DateTime.UtcNow);

        // Written an hour before the other review, so the two differ in date as well as in rating.
        ExplorersEarlierSoldTrailReview = new TourReviewWriter().Write(
            new TourReviewContent(2, "Previše hodanja za ono što se vidi.", []),
            true,
            [TourExecutionSeed.ExplorersTwoThirdsSoldTrail],
            null,
            DateTime.UtcNow.AddHours(-1));
    }

    public static TourReview[] All => [SecondExplorersSoldTrailReview, ExplorersEarlierSoldTrailReview];
}
