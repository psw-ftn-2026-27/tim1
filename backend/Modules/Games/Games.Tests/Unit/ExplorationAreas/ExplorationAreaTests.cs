using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.ExplorationAreas;

public sealed class ExplorationAreaTests
{
    // An area of 500 m around the square; 0.0027° of latitude is about 300 m and 0.009° about 1 km.
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly AreaBoundary AroundTheSquare = new(Square, 500);
    private static readonly ExplorableChallenge QuizAtTheSquare = new(Guid.NewGuid(), ChallengeType.Quiz, Square);
    private static readonly ExplorableChallenge SocialNorthOfTheSquare = new(Guid.NewGuid(), ChallengeType.Social, new Location(45.2578, 19.8451));
    private static readonly ExplorableChallenge LocationSouthOfTheSquare = new(Guid.NewGuid(), ChallengeType.Location, new Location(45.2524, 19.8451));
    private static readonly ExplorableChallenge QuizFarAway = new(Guid.NewGuid(), ChallengeType.Quiz, new Location(45.2700, 19.8451));
    private static readonly DateTime Evening = new(2026, 12, 9, 20, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_area_is_a_draft()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);

        area.Status.Should().Be(ExplorationAreaStatus.Draft);
        area.ArchivedAt.Should().BeNull();
        area.ArchivedChallengeIds.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "Ulice oko trga.")]
    [InlineData("Stari grad", " ")]
    public void Area_without_a_name_or_description_is_not_created(string name, string description)
    {
        var creation = () => new ExplorationArea(name, description, AroundTheSquare);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Draft_area_changes_its_details()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);
        var boundary = new AreaBoundary(Square, 900);

        area.Update("Centar", "Šire oko trga.", boundary);

        area.Name.Should().Be("Centar");
        area.Description.Should().Be("Šire oko trga.");
        area.Boundary.Should().Be(boundary);
    }

    [Fact]
    public void Published_area_cannot_be_changed()
    {
        var area = PublishedArea();

        var update = () => area.Update("Centar", "Šire oko trga.", new AreaBoundary(Square, 900));

        update.Should().Throw<DomainException>();
        area.Name.Should().Be("Stari grad");
    }

    [Fact]
    public void Draft_area_with_three_published_challenges_inside_and_no_overlap_is_published()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);
        var farAwayArea = new AreaBoundary(new Location(45.3, 19.9), 500);

        area.Publish([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], [farAwayArea]);

        area.Status.Should().Be(ExplorationAreaStatus.Published);
    }

    [Fact]
    public void Area_with_fewer_than_three_published_challenges_inside_is_not_published()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);

        var publish = () => area.Publish([QuizAtTheSquare, SocialNorthOfTheSquare, QuizFarAway], []);

        publish.Should().Throw<DomainException>();
        area.Status.Should().Be(ExplorationAreaStatus.Draft);
    }

    [Fact]
    public void Area_that_overlaps_a_published_area_is_not_published()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);
        var neighbouringArea = new AreaBoundary(new Location(45.2600, 19.8451), 500);

        var publish = () => area.Publish([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], [neighbouringArea]);

        publish.Should().Throw<DomainException>();
        area.Status.Should().Be(ExplorationAreaStatus.Draft);
    }

    [Fact]
    public void Published_area_cannot_be_published_again()
    {
        var area = PublishedArea();

        var publish = () => area.Publish([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], []);

        publish.Should().Throw<DomainException>();
    }

    [Fact]
    public void Archiving_a_published_area_records_when_it_was_archived()
    {
        var area = PublishedArea();

        area.Archive([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], Evening);

        area.Status.Should().Be(ExplorationAreaStatus.Archived);
        area.ArchivedAt.Should().Be(Evening);
    }

    [Fact]
    public void Archiving_keeps_only_the_published_challenges_inside_the_circle_at_that_moment()
    {
        var area = PublishedArea();

        area.Archive([QuizAtTheSquare, LocationSouthOfTheSquare, QuizFarAway], Evening);

        area.ArchivedChallengeIds.Should().BeEquivalentTo([QuizAtTheSquare.Id, LocationSouthOfTheSquare.Id]);
    }

    [Fact]
    public void Draft_area_cannot_be_archived()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);

        var archive = () => area.Archive([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], Evening);

        archive.Should().Throw<DomainException>();
        area.Status.Should().Be(ExplorationAreaStatus.Draft);
        area.ArchivedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(ExplorationAreaStatus.Draft)]
    [InlineData(ExplorationAreaStatus.Archived)]
    public void Draft_and_archived_areas_can_be_deleted(ExplorationAreaStatus status)
    {
        var area = status == ExplorationAreaStatus.Draft
            ? new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare)
            : ArchivedArea();

        var delete = area.Delete;

        delete.Should().NotThrow();
    }

    [Fact]
    public void Published_area_cannot_be_deleted()
    {
        var area = PublishedArea();

        var delete = area.Delete;

        delete.Should().Throw<DomainException>();
    }

    private static ExplorationArea PublishedArea()
    {
        var area = new ExplorationArea("Stari grad", "Ulice oko trga.", AroundTheSquare);
        area.Publish([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], []);
        return area;
    }

    private static ExplorationArea ArchivedArea()
    {
        var area = PublishedArea();
        area.Archive([QuizAtTheSquare, SocialNorthOfTheSquare, LocationSouthOfTheSquare], Evening);
        return area;
    }
}
