using FluentAssertions;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.GastroChallenges;

public sealed class GastroChallengeTests
{
    private static readonly DateTime Publication = new(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime End = Publication.AddDays(7);
    private static readonly ChallengeArea Area = new(new Location(45.2551, 19.8451), 3000);
    private static readonly ChallengePeriod Period = new(Publication, End);
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Venue = Guid.NewGuid();
    private static readonly Guid Photo = Guid.NewGuid();
    private static readonly DishOffer Burek = new("Burek sa sirom", "Od domaćih kora", 250);

    [Theory]
    [InlineData("", "Burek", "Novi Sad")]
    [InlineData("Najbolji burek", " ", "Novi Sad")]
    [InlineData("Najbolji burek", "Burek", "")]
    public void Challenge_without_a_name_dish_or_city_is_not_created(string name, string dish, string city)
    {
        var creation = () => new GastroChallenge(name, dish, city, Area, Period);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_is_ongoing_from_the_moment_it_is_published()
    {
        var challenge = PublishedChallenge();

        var isOngoing = challenge.IsOngoingAt(Publication);

        isOngoing.Should().BeTrue();
    }

    [Fact]
    public void Challenge_is_ongoing_just_before_its_end()
    {
        var challenge = PublishedChallenge();

        var isOngoing = challenge.IsOngoingAt(End.AddTicks(-1));

        isOngoing.Should().BeTrue();
    }

    [Fact]
    public void Challenge_is_over_at_the_moment_of_its_end()
    {
        var challenge = PublishedChallenge();

        var isOngoing = challenge.IsOngoingAt(End);

        isOngoing.Should().BeFalse();
    }

    [Fact]
    public void Same_venue_cannot_enter_a_challenge_twice()
    {
        var challenge = ChallengeWithEntry();

        var secondEntry = () => challenge.Enter(Owner, Venue, Area.Center, Burek, Photo, Publication);

        secondEntry.Should().Throw<DomainException>();
        challenge.Entries.Should().ContainSingle();
    }

    [Fact]
    public void Venue_cannot_enter_a_challenge_that_has_ended()
    {
        var challenge = PublishedChallenge();

        var entry = () => challenge.Enter(Owner, Venue, Area.Center, Burek, Photo, End);

        entry.Should().Throw<DomainException>();
        challenge.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Entry_cannot_be_changed_after_the_challenge_has_ended()
    {
        var challenge = ChallengeWithEntry();
        var newDish = new DishOffer("Burek sa mesom", "Od domaćih kora", 280);

        var change = () => challenge.ChangeEntry(Owner, newDish, Photo, hasTasting: false, End);

        change.Should().Throw<DomainException>();
        challenge.Entries.Single().Dish.Should().Be(Burek);
    }

    [Fact]
    public void Entry_cannot_be_withdrawn_after_the_challenge_has_ended()
    {
        var challenge = ChallengeWithEntry();

        var withdrawal = () => challenge.WithdrawEntry(Owner, hasTasting: false, End);

        withdrawal.Should().Throw<DomainException>();
        challenge.Entries.Should().ContainSingle();
    }

    // The radius is 3000 m, and this far north of the center is about 2999 m.
    [Fact]
    public void Venue_just_inside_the_area_can_enter()
    {
        var challenge = PublishedChallenge();
        var location = new Location(Area.Center.Latitude + 0.02697, Area.Center.Longitude);

        challenge.Enter(Owner, Venue, location, Burek, Photo, Publication);

        challenge.Entries.Should().ContainSingle(entry => entry.VenueId == Venue);
    }

    // The radius is 3000 m, and this far north of the center is about 3001 m.
    [Fact]
    public void Venue_just_outside_the_area_cannot_enter()
    {
        var challenge = PublishedChallenge();
        var location = new Location(Area.Center.Latitude + 0.02699, Area.Center.Longitude);

        var entry = () => challenge.Enter(Owner, Venue, location, Burek, Photo, Publication);

        entry.Should().Throw<DomainException>();
        challenge.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Venue_cannot_enter_without_a_photo()
    {
        var challenge = PublishedChallenge();

        var entry = () => challenge.Enter(Owner, Venue, Area.Center, Burek, Guid.Empty, Publication);

        entry.Should().Throw<DomainException>();
        challenge.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Entry_cannot_be_changed_after_its_dish_has_been_tasted()
    {
        var challenge = ChallengeWithEntry();
        var newDish = new DishOffer("Burek sa mesom", "Od domaćih kora", 280);

        var change = () => challenge.ChangeEntry(Owner, newDish, Photo, hasTasting: true, Publication);

        change.Should().Throw<DomainException>();
        challenge.Entries.Single().Dish.Should().Be(Burek);
    }

    [Fact]
    public void Entry_cannot_be_withdrawn_after_its_dish_has_been_tasted()
    {
        var challenge = ChallengeWithEntry();

        var withdrawal = () => challenge.WithdrawEntry(Owner, hasTasting: true, Publication);

        withdrawal.Should().Throw<DomainException>();
        challenge.Entries.Should().ContainSingle();
    }

    [Fact]
    public void Dish_cannot_be_tasted_after_the_challenge_has_ended()
    {
        var challenge = ChallengeWithEntry();
        var entryId = challenge.Entries.Single().Id;

        var tasting = () => challenge.EnsureCanTaste(entryId, Area.Center, Area.Center, End);

        tasting.Should().Throw<DomainException>();
    }

    [Fact]
    public void Dish_of_a_venue_that_has_not_entered_cannot_be_tasted()
    {
        var challenge = ChallengeWithEntry();

        var tasting = () => challenge.EnsureCanTaste(Guid.NewGuid(), Area.Center, Area.Center, Publication);

        tasting.Should().Throw<NotFoundException>();
    }

    // This far north of the venue is about 49.9 m.
    [Fact]
    public void Dish_can_be_tasted_just_under_50_meters_from_the_venue()
    {
        var challenge = ChallengeWithEntry();
        var entryId = challenge.Entries.Single().Id;
        var position = new Location(Area.Center.Latitude + 0.000449, Area.Center.Longitude);

        var tasting = () => challenge.EnsureCanTaste(entryId, position, Area.Center, Publication);

        tasting.Should().NotThrow();
    }

    // This far north of the venue is about 50.1 m.
    [Fact]
    public void Dish_cannot_be_tasted_just_over_50_meters_from_the_venue()
    {
        var challenge = ChallengeWithEntry();
        var entryId = challenge.Entries.Single().Id;
        var position = new Location(Area.Center.Latitude + 0.000451, Area.Center.Longitude);

        var tasting = () => challenge.EnsureCanTaste(entryId, position, Area.Center, Publication);

        tasting.Should().Throw<DomainException>();
    }

    private static GastroChallenge ChallengeWithEntry()
    {
        var challenge = PublishedChallenge();
        challenge.Enter(Owner, Venue, Area.Center, Burek, Photo, Publication);
        return challenge;
    }

    private static GastroChallenge PublishedChallenge()
    {
        return new GastroChallenge("Najbolji burek", "Burek", "Novi Sad", Area, Period);
    }
}
