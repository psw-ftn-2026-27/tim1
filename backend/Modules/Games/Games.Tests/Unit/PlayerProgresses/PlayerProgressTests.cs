using FluentAssertions;
using Games.Domain.PlayerProgresses;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.PlayerProgresses;

public class PlayerProgressTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(6, 60)]
    public void A_tour_awards_ten_experience_points_for_each_required_keypoint(int requiredKeypoints, int expectedPoints)
    {
        var progress = new PlayerProgress(Guid.NewGuid());
        var tourId = Guid.NewGuid();
        var firstSessionId = Guid.NewGuid();

        var reward = progress.AwardTourReward(tourId, firstSessionId, requiredKeypoints);

        reward.TourId.Should().Be(tourId);
        reward.FirstCompletedSessionId.Should().Be(firstSessionId);
        reward.ExperiencePointsAwarded.Should().Be(expectedPoints);
    }

    [Fact]
    public void An_existing_tour_reward_keeps_its_original_points_and_session()
    {
        var progress = new PlayerProgress(Guid.NewGuid());
        var tourId = Guid.NewGuid();
        var original = progress.AwardTourReward(tourId, Guid.NewGuid(), 6);

        var reward = progress.AwardTourReward(tourId, Guid.NewGuid(), 8);

        reward.Should().BeSameAs(original);
        progress.TourRewards.Should().ContainSingle();
    }

    [Fact]
    public void An_unknown_historical_count_cannot_award_a_tour_reward()
    {
        var progress = new PlayerProgress(Guid.NewGuid());

        var claim = () => progress.AwardTourReward(Guid.NewGuid(), Guid.NewGuid(), null);

        claim.Should().Throw<DomainException>();
        progress.TourRewards.Should().BeEmpty();
    }
}
