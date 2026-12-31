using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.ScratchRewards;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.ScratchRewards;

public class ScratchRewardOfferingTests
{
    /// <summary>A Saturday, so the next Monday is 4 January 2027.</summary>
    private static readonly DateTime Now = new(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);

    private static readonly Guid Owner = WellKnownUsers.Explorer;

    private static readonly ScratchRewardOffering Offering = new(new ScratchCalendar(DayOfWeek.Monday));

    private static Product CreateTour(Guid ownerId, decimal price = 1200m) =>
        new(new ProductReference(ProductType.Tour, Guid.Parse("60000000-0000-0000-0000-000000000001")),
            "Walk around the Petrovaradin fortress", price, ownerId);

    [Fact]
    public void Second_reward_for_the_same_tour_and_date_is_not_offered()
    {
        var tour = CreateTour(Owner);
        var existing = Offering.Offer(Owner, tour, [], 20, 10, Now);

        var offering = () => Offering.Offer(Owner, tour, [existing], 30, 5, Now);

        offering.Should().Throw<DomainException>();
    }

    [Fact]
    public void New_reward_is_offered_after_the_first_one_is_withdrawn()
    {
        var tour = CreateTour(Owner);
        var withdrawn = Offering.Offer(Owner, tour, [], 20, 10, Now);
        withdrawn.Withdraw(new DateOnly(2027, 1, 2));

        var reward = Offering.Offer(Owner, tour, [withdrawn], 30, 5, Now);

        reward.ScratchDate.Should().Be(withdrawn.ScratchDate);
    }

    [Fact]
    public void Reward_on_a_tour_of_another_owner_is_not_offered()
    {
        var tour = CreateTour(WellKnownUsers.SecondExplorer);

        var offering = () => Offering.Offer(Owner, tour, [], 20, 10, Now);

        offering.Should().Throw<DomainException>();
    }

    [Fact]
    public void Reward_on_a_free_tour_is_not_offered()
    {
        var tour = CreateTour(Owner, 0m);

        var offering = () => Offering.Offer(Owner, tour, [], 20, 10, Now);

        offering.Should().Throw<DomainException>();
    }
}
