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
    private static readonly Guid FirstImageId = Guid.NewGuid();
    private static readonly Guid SecondImageId = Guid.NewGuid();
    private static readonly TourReviewContent GoodReview = new(4, "Odlična tura.", [FirstImageId]);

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
        var execution = new TourExecutionStarter().Start(WellKnownUsers.Explorer, TourId, FarAway, true, [], keypoints);
        foreach (var keypoint in keypoints.Take(reachedKeypoints))
        {
            execution.CheckPosition(keypoint.Location, keypoints, []);
        }
        return execution;
    }

    [Fact]
    public void Tourist_who_walked_most_of_a_purchased_tour_writes_a_review()
    {
        var execution = CreateExecution(2);
        var now = DateTime.UtcNow;

        var review = new TourReviewWriter().Write(GoodReview, true, [execution], null, now);

        review.TouristId.Should().Be(WellKnownUsers.Explorer);
        review.TourId.Should().Be(TourId);
        review.Rating.Should().Be(4);
        review.Comment.Should().Be("Odlična tura.");
        review.ImageIds.Should().Equal(FirstImageId);
        review.CompletionPercentage.Should().Be(execution.CompletionPercentage);
        review.CreatedAt.Should().Be(now);
        review.LastModifiedAt.Should().Be(now);
    }

    [Fact]
    public void Tour_that_the_tourist_has_not_purchased_cannot_be_reviewed()
    {
        var execution = CreateExecution(2);

        var writing = () => new TourReviewWriter().Write(GoodReview, false, [execution], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_that_the_tourist_has_never_walked_cannot_be_reviewed()
    {
        var writing = () => new TourReviewWriter().Write(GoodReview, true, [], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tour_walked_up_to_thirty_five_percent_cannot_be_reviewed()
    {
        var execution = CreateExecution(1);

        var writing = () => new TourReviewWriter().Write(GoodReview, true, [execution], null, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Most_walked_session_counts_even_when_a_later_session_has_just_started()
    {
        var walkedSession = CreateExecution(2);
        walkedSession.Abandon();
        var freshSession = CreateExecution(0);

        var review = new TourReviewWriter().Write(GoodReview, true, [walkedSession, freshSession], null, DateTime.UtcNow);

        review.CompletionPercentage.Should().Be(walkedSession.CompletionPercentage);
    }

    [Fact]
    public void Tour_is_reviewed_on_the_seventh_day_after_the_last_activity()
    {
        var execution = CreateExecution(2);
        var now = execution.LastActivityAt.AddDays(7);

        var review = new TourReviewWriter().Write(GoodReview, true, [execution], null, now);

        review.CreatedAt.Should().Be(now);
    }

    [Fact]
    public void Tour_cannot_be_reviewed_more_than_seven_days_after_the_last_activity()
    {
        var execution = CreateExecution(2);
        var now = execution.LastActivityAt.AddDays(7).AddMinutes(1);

        var writing = () => new TourReviewWriter().Write(GoodReview, true, [execution], null, now);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_cannot_review_the_same_tour_twice()
    {
        var execution = CreateExecution(2);
        var existingReview = new TourReviewWriter().Write(GoodReview, true, [execution], null, DateTime.UtcNow);

        var writing = () => new TourReviewWriter().Write(GoodReview, true, [execution], existingReview, DateTime.UtcNow);

        writing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Tourist_changes_the_rating_comment_and_images_of_their_review()
    {
        var execution = CreateExecution(2);
        var review = new TourReviewWriter().Write(GoodReview, true, [execution], null, DateTime.UtcNow);
        var later = DateTime.UtcNow.AddDays(1);

        new TourReviewWriter().Edit(review, new TourReviewContent(2, "Ipak prosečna.", [SecondImageId]), true, [execution], later);

        review.Rating.Should().Be(2);
        review.Comment.Should().Be("Ipak prosečna.");
        review.ImageIds.Should().Equal(SecondImageId);
        review.LastModifiedAt.Should().Be(later);
        review.CreatedAt.Should().BeBefore(later);
    }

    [Fact]
    public void Changing_a_review_returns_the_images_it_no_longer_shows()
    {
        var execution = CreateExecution(2);
        var review = new TourReviewWriter().Write(new TourReviewContent(4, "Odlična tura.", [FirstImageId, SecondImageId]), true, [execution], null, DateTime.UtcNow);

        var removedImageIds = new TourReviewWriter().Edit(review, new TourReviewContent(4, "Odlična tura.", [SecondImageId]), true, [execution], DateTime.UtcNow);

        removedImageIds.Should().Equal(FirstImageId);
    }

    [Fact]
    public void Review_cannot_be_changed_more_than_seven_days_after_the_last_activity()
    {
        var execution = CreateExecution(2);
        var review = new TourReviewWriter().Write(GoodReview, true, [execution], null, DateTime.UtcNow);
        var now = execution.LastActivityAt.AddDays(7).AddMinutes(1);

        var editing = () => new TourReviewWriter().Edit(review, new TourReviewContent(1, "Promenjeno.", []), true, [execution], now);

        editing.Should().Throw<DomainException>();
        review.Rating.Should().Be(4);
    }

    [Fact]
    public void Review_of_a_tour_that_is_no_longer_purchased_cannot_be_changed()
    {
        var execution = CreateExecution(2);
        var review = new TourReviewWriter().Write(GoodReview, true, [execution], null, DateTime.UtcNow);

        var editing = () => new TourReviewWriter().Edit(review, new TourReviewContent(1, "Promenjeno.", []), false, [execution], DateTime.UtcNow);

        editing.Should().Throw<DomainException>();
        review.Rating.Should().Be(4);
    }
}
