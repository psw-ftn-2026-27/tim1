using Exploration.Domain.TourExecutions;
using Exploration.Domain.TourReviews;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourReviews;

public class TourRatingCalculatorTests
{
    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Guid OtherTourId = Guid.NewGuid();

    // A review of a tour whose single keypoint the tourist reached, so the tourist may review it.
    private static TourReview CreateReview(Guid tourId, int rating)
    {
        var location = new Coordinate(45.0, 19.0);
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja", "Opis ture.", TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Tačka", "Opis tačke.", Guid.NewGuid(), null, true, location);
        var execution = new TourExecutionStarter().Start(WellKnownUsers.Explorer, tourId, location, true, [], tour.Keypoints);
        execution.CheckPosition(location, tour.Keypoints, tour.Storypoints);
        return new TourReviewWriter().Write(new TourReviewContent(rating, "Komentar.", []), true, [execution], null, DateTime.UtcNow);
    }

    [Fact]
    public void Summary_holds_the_average_the_count_and_how_many_reviews_gave_each_rating()
    {
        var reviews = new[] { CreateReview(TourId, 5), CreateReview(TourId, 5), CreateReview(TourId, 4), CreateReview(TourId, 1) };

        var summary = new TourRatingCalculator().Summarize(TourId, reviews);

        summary.AverageRating.Should().Be(3.75);
        summary.ReviewCount.Should().Be(4);
        summary.RatingCounts.Should().Equal(1, 0, 0, 1, 2);
    }

    [Fact]
    public void Tour_without_reviews_has_no_average_and_no_rating_counted()
    {
        var summary = new TourRatingCalculator().Summarize(TourId, []);

        summary.AverageRating.Should().BeNull();
        summary.ReviewCount.Should().Be(0);
        summary.RatingCounts.Should().Equal(0, 0, 0, 0, 0);
    }

    [Fact]
    public void Review_of_another_tour_cannot_enter_the_summary()
    {
        var reviews = new[] { CreateReview(TourId, 5), CreateReview(OtherTourId, 1) };

        var summarizing = () => new TourRatingCalculator().Summarize(TourId, reviews);

        summarizing.Should().Throw<DomainException>();
    }
}
