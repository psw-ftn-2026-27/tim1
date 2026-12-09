using Exploration.Domain.TourExecutions;
using Exploration.Domain.TourReviews;
using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.TourReviews;

public class TourReviewWriterTests
{
    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Coordinate First = new(45.0, 19.0);
    private static readonly Coordinate Second = new(45.1, 19.0);
    private static readonly Coordinate Third = new(45.2, 19.0);
    private static readonly Coordinate FarAway = new(44.0, 20.0);

    private static IReadOnlyList<Keypoint> CreateKeypoints()
    {
        var tour = new Tour(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Opis ture.", TourDifficulty.Easy, ["istorija"], new GroupSize(1, 10));
        tour.AddKeypoint("Prva tačka", "Opis prve tačke.", Guid.NewGuid(), null, true, First);
        tour.AddKeypoint("Druga tačka", "Opis druge tačke.", Guid.NewGuid(), null, true, Second);
        tour.AddKeypoint("Treća tačka", "Opis treće tačke.", Guid.NewGuid(), null, true, Third);
        return tour.Keypoints;
    }

    // Each position check reaches one more keypoint, in the order the author set.
    private static TourExecution CreateExecution(int reachedKeypoints)
    {
        var keypoints = CreateKeypoints();
        var execution = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourId, FarAway, true, []);
        foreach (var keypoint in keypoints.Take(reachedKeypoints))
        {
            execution.CheckPosition(keypoint.Location, keypoints);
        }
        return execution;
    }

    [Fact]
    public void Tourist_who_walked_most_of_a_purchased_tour_writes_a_review()
    {
        var execution = CreateExecution(2);
        var now = DateTime.UtcNow;

        var review = new TourReviewWriter().Write(4, "Odlična tura.", true, [execution], null, now);

        review.TouristId.Should().Be(WellKnownUsers.Explorer);
        review.TourId.Should().Be(TourId);
        review.Rating.Should().Be(4);
        review.Comment.Should().Be("Odlična tura.");
        review.CompletionPercentage.Should().Be(execution.CompletionPercentage);
        review.CreatedAt.Should().Be(now);
        review.LastModifiedAt.Should().Be(now);
    }

    [Fact]
    public void Tour_that_the_tourist_has_not_purchased_cannot_be_reviewed()
    {
        var execution = CreateExecution(2);

        var writing = () => new TourReviewWriter().Write(4, "Odlična tura.", false, [execution], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_that_the_tourist_has_never_walked_cannot_be_reviewed()
    {
        var writing = () => new TourReviewWriter().Write(4, "Odlična tura.", true, [], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_walked_up_to_thirty_five_percent_cannot_be_reviewed()
    {
        var execution = CreateExecution(1);

        var writing = () => new TourReviewWriter().Write(4, "Odlična tura.", true, [execution], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Most_walked_session_counts_even_when_a_later_session_has_just_started()
    {
        var walkedSession = CreateExecution(2);
        walkedSession.Abandon();
        var freshSession = CreateExecution(0);

        var review = new TourReviewWriter().Write(4, "Odlična tura.", true, [walkedSession, freshSession], null, DateTime.UtcNow);

        review.CompletionPercentage.Should().Be(walkedSession.CompletionPercentage);
    }

    [Fact]
    public void Tour_is_reviewed_on_the_seventh_day_after_the_last_activity()
    {
        var execution = CreateExecution(2);
        var now = execution.LastActivityAt.AddDays(7);

        var review = new TourReviewWriter().Write(4, "Odlična tura.", true, [execution], null, now);

        review.CreatedAt.Should().Be(now);
    }

    [Fact]
    public void Tour_cannot_be_reviewed_more_than_seven_days_after_the_last_activity()
    {
        var execution = CreateExecution(2);
        var now = execution.LastActivityAt.AddDays(7).AddMinutes(1);

        var writing = () => new TourReviewWriter().Write(4, "Odlična tura.", true, [execution], null, now);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_cannot_review_the_same_tour_twice()
    {
        var execution = CreateExecution(2);
        var existingReview = new TourReviewWriter().Write(4, "Odlična tura.", true, [execution], null, DateTime.UtcNow);

        var writing = () => new TourReviewWriter().Write(5, "Još bolja tura.", true, [execution], existingReview, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_must_be_from_one_to_five(int rating)
    {
        var execution = CreateExecution(2);

        var writing = () => new TourReviewWriter().Write(rating, "Odlična tura.", true, [execution], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Review_requires_a_comment(string comment)
    {
        var execution = CreateExecution(2);

        var writing = () => new TourReviewWriter().Write(4, comment, true, [execution], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }
}
