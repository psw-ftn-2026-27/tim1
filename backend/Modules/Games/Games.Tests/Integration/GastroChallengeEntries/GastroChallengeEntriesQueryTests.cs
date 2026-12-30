using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeEntries;
using Games.Tests.Integration.Seeds;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeEntries;

public sealed class GastroChallengeEntriesQueryTests : BaseIntegrationTest
{
    private static readonly string Url =
        $"/api/games/gastro-challenges/{GastroChallengeSeed.OngoingEndingFirst.Id}/entries/mine";

    public GastroChallengeEntriesQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_of_a_venue_outside_the_area_sees_why_entering_is_not_possible()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.KonakSirmijum, "venue");

        var myEntry = await client.GetFromJsonAsync<MyEntryDto>(Url, JsonOptions);

        myEntry!.Entry.Should().BeNull();
        myEntry.Obstacle.Should().Be(MyEntryObstacle.OutsideArea);
    }

    [Fact]
    public async Task Owner_without_a_venue_sees_that_entering_is_not_possible_because_of_that()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "venue");

        var myEntry = await client.GetFromJsonAsync<MyEntryDto>(Url, JsonOptions);

        myEntry!.VenueName.Should().BeNull();
        myEntry.Obstacle.Should().Be(MyEntryObstacle.NoVenue);
    }

    [Fact]
    public async Task Owner_sees_that_an_entry_with_a_tasted_dish_can_no_longer_be_changed()
    {
        var client = Factory.CreateClientFor(DemoVenueOwners.KafeterijaGradskiTrg, "venue");
        var url = $"/api/games/gastro-challenges/{GastroChallengeSeed.OngoingWithTastings.Id}/entries/mine";

        var myEntry = await client.GetFromJsonAsync<MyEntryDto>(url, JsonOptions);

        myEntry!.Entry!.CanBeChanged.Should().BeFalse();
    }
}
