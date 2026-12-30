using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Purchases;
using Payment.Domain.ScratchCards;
using Payment.Domain.ScratchRewards;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Unit.ScratchCards;

public class ScratchCardDrawTests
{
    /// <summary>4 January 2100 is a Monday, far enough ahead for a coupon to still expire in the future.</summary>
    private static readonly DateTime MondayNoon = new(2100, 1, 4, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateOnly Monday = new(2100, 1, 4);

    private static readonly Guid User = WellKnownUsers.Explorer;

    private static readonly Guid Author = WellKnownUsers.SecondExplorer;

    private static readonly ScratchCardDraw CardDraw = new(new ScratchCalendar(DayOfWeek.Monday));

    private static Product CreateTour(Guid ownerId) =>
        new(new ProductReference(ProductType.Tour, Guid.NewGuid()), "Walk around the fortress", 1200m, ownerId);

    private static ScratchReward CreateReward(Product tour, int quantity = 10) =>
        new(tour.OwnerId, tour.Id, 20, quantity, Monday);

    [Fact]
    public void User_gets_neither_their_own_tour_nor_one_they_bought()
    {
        var ownTour = CreateTour(User);
        var boughtTour = CreateTour(Author);
        var otherTour = CreateTour(Author);
        var otherReward = CreateReward(otherTour, 1);
        var purchase = new Purchase(User, boughtTour.Reference, 1200m);

        var draw = CardDraw.Draw(
            User,
            [CreateReward(ownTour, 100), CreateReward(boughtTour, 100), otherReward],
            [ownTour, boughtTour, otherTour],
            [purchase],
            MondayNoon,
            new Random());

        draw.Card.RewardId.Should().Be(otherReward.Id);
    }

    [Fact]
    public void Nothing_is_given_when_only_own_and_bought_tours_are_offered()
    {
        var ownTour = CreateTour(User);
        var boughtTour = CreateTour(Author);
        var purchase = new Purchase(User, boughtTour.Reference, 1200m);

        var drawing = () => CardDraw.Draw(
            User,
            [CreateReward(ownTour), CreateReward(boughtTour)],
            [ownTour, boughtTour],
            [purchase],
            MondayNoon,
            new Random());

        drawing.Should().Throw<DomainException>();
    }

    [Fact]
    public void Every_remaining_piece_has_the_same_chance()
    {
        var commonTour = CreateTour(Author);
        var rareTour = CreateTour(Author);

        var drawnProducts = Enumerable.Range(0, 10)
            .Select(piece => CardDraw.Draw(
                User,
                [CreateReward(commonTour, 9), CreateReward(rareTour, 1)],
                [commonTour, rareTour],
                [],
                MondayNoon,
                new PickedPiece(piece)).Coupon.ProductId)
            .ToList();

        drawnProducts.Count(productId => productId == commonTour.Id).Should().Be(9);
        drawnProducts.Count(productId => productId == rareTour.Id).Should().Be(1);
    }

    [Fact]
    public void Nothing_is_given_outside_the_scratch_day()
    {
        var tour = CreateTour(Author);

        var drawing = () => CardDraw.Draw(
            User, [CreateReward(tour)], [tour], [], MondayNoon.AddDays(1), new Random());

        drawing.Should().Throw<DomainException>();
    }

    /// <summary>A source of randomness that always lands on the same piece.</summary>
    private sealed class PickedPiece : Random
    {
        private readonly int _piece;

        public PickedPiece(int piece)
        {
            _piece = piece;
        }

        public override int Next(int maxValue) => _piece;
    }
}
