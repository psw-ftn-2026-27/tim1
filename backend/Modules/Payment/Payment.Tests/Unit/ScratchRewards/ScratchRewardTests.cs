using FluentAssertions;
using Payment.Domain.ScratchRewards;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.ScratchRewards;

public class ScratchRewardTests
{
    private static readonly DateOnly ScratchDate = new(2027, 1, 4);

    private static ScratchReward CreateReward(int percent = 20, int quantity = 10) =>
        new(WellKnownUsers.Explorer, Guid.Parse("60000000-0000-0000-0000-000000000001"),
            percent, quantity, ScratchDate);

    [Theory]
    [InlineData(0, 10)]
    [InlineData(101, 10)]
    [InlineData(20, 0)]
    [InlineData(20, 101)]
    public void Reward_outside_the_allowed_discount_or_quantity_is_not_made(int percent, int quantity)
    {
        var creation = () => CreateReward(percent, quantity);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(100, 100)]
    public void Reward_on_the_edge_of_the_allowed_discount_and_quantity_is_made(int percent, int quantity)
    {
        var reward = CreateReward(percent, quantity);

        reward.Percent.Should().Be(percent);
        reward.Quantity.Should().Be(quantity);
    }

    [Fact]
    public void Piece_is_not_given_after_the_last_one()
    {
        var reward = CreateReward(quantity: 1);
        reward.Give(ScratchDate);

        var giving = () => reward.Give(ScratchDate);

        giving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Withdrawn_reward_is_not_given()
    {
        var reward = CreateReward();
        reward.Withdraw(ScratchDate.AddDays(-1));

        var giving = () => reward.Give(ScratchDate);

        giving.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Reward_is_not_given_outside_its_scratch_day(int daysFromScratchDay)
    {
        var reward = CreateReward();

        var giving = () => reward.Give(ScratchDate.AddDays(daysFromScratchDay));

        giving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Reward_is_withdrawn_the_day_before_its_scratch_day()
    {
        var reward = CreateReward();

        reward.Withdraw(ScratchDate.AddDays(-1));

        reward.StatusOn(ScratchDate).Should().Be(ScratchRewardStatus.Withdrawn);
    }

    [Fact]
    public void Reward_is_not_withdrawn_on_its_scratch_day()
    {
        var reward = CreateReward();

        var withdrawal = () => reward.Withdraw(ScratchDate);

        withdrawal.Should().Throw<DomainException>();
    }
}
