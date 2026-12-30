using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Games.Infrastructure.Persistence;
using Hospitality.Application.VenueOverview;
using Hospitality.Application.Venues;
using Hospitality.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Hospitality.Tests.Integration.VenueOverview;

public class VenueOverviewQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/hospitality/venues/mine";
    private const string AwardsUrl = "/api/hospitality/venues/mine/awards";

    public VenueOverviewQueryTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_sees_their_venue()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var venue = await client.GetFromJsonAsync<VenueDto>(Url, JsonOptions);

        venue!.Id.Should().Be(VenueSeed.Vidikovac.Id);
        venue.Name.Should().Be(VenueSeed.Vidikovac.Name);
        venue.Latitude.Should().Be(VenueSeed.Vidikovac.Location.Latitude);
    }

    [Fact]
    public async Task Owner_never_sees_the_venue_of_another_owner()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "venue");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Explorer_has_no_venue_page()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Owner_sees_an_award_for_every_challenge_their_venue_has_won_newest_first()
    {
        var oldest = EndedChallenge("Pita", "Novi Sad", daysSinceEnd: 30);
        var newest = EndedChallenge("Čorba", "Beograd", daysSinceEnd: 1);
        var middle = EndedChallenge("Burek", "Irig", daysSinceEnd: 10);
        Factory.Reseed<GamesDbContext>(
        [
            oldest, .. ComparisonsWonBy(oldest.Entries[0], oldest),
            newest, .. ComparisonsWonBy(newest.Entries[0], newest),
            middle, .. ComparisonsWonBy(middle.Entries[0], middle)
        ]);
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var awards = await client.GetFromJsonAsync<List<VenueAwardDto>>(AwardsUrl, JsonOptions);

        awards!.Select(award => award.ChallengeId).Should().Equal(newest.Id, middle.Id, oldest.Id);
        awards![0].Dish.Should().Be(newest.Dish);
        awards[0].City.Should().Be(newest.City);
        awards[0].EndedAt.Should().BeCloseTo(newest.Period.EndsAt, TimeSpan.FromTicks(10));
    }

    [Fact]
    public async Task Owner_whose_venue_lost_an_ended_challenge_has_no_awards()
    {
        var lost = EndedChallenge("Pita", "Novi Sad", daysSinceEnd: 1);
        Factory.Reseed<GamesDbContext>([lost, .. ComparisonsWonBy(lost.Entries[1], lost)]);
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var awards = await client.GetFromJsonAsync<List<VenueAwardDto>>(AwardsUrl, JsonOptions);

        awards.Should().BeEmpty();
    }

    [Fact]
    public async Task Owner_without_a_venue_has_no_awards()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "venue");

        var awards = await client.GetFromJsonAsync<List<VenueAwardDto>>(AwardsUrl, JsonOptions);

        awards.Should().BeEmpty();
    }

    // The first entry belongs to Vidikovac and the second one to a rival venue.
    private static GastroChallenge EndedChallenge(string dish, string city, int daysSinceEnd)
    {
        var endsAt = DateTime.UtcNow.AddDays(-daysSinceEnd);
        var startsAt = endsAt.AddDays(-2);
        var center = new Location(VenueSeed.Vidikovac.Location.Latitude, VenueSeed.Vidikovac.Location.Longitude);
        var challenge = new GastroChallenge($"Izazov: {dish}", dish, city,
            new ChallengeArea(center, 1000), new ChallengePeriod(startsAt, endsAt));
        challenge.Enter(VenueSeed.VidikovacOwner, VenueSeed.Vidikovac.Id, center,
            new DishOffer("Specijalitet Vidikovca", "Po receptu kuće", 410), Guid.NewGuid(), startsAt);
        challenge.Enter(Guid.NewGuid(), Guid.NewGuid(), center,
            new DishOffer("Specijalitet suparnika", "Sa domaćim hlebom", 450), Guid.NewGuid(), startsAt);
        return challenge;
    }

    // Enough explorers for a winner compare the two dishes, and all of them choose the same one.
    private static IEnumerable<TastingLog> ComparisonsWonBy(ChallengeEntry winner, GastroChallenge challenge)
    {
        var startsAt = challenge.Period.StartsAt;
        return Enumerable.Range(0, GastroRankingCalculator.MinExplorers).Select(_ =>
        {
            var log = new TastingLog(challenge.Id, Guid.NewGuid());
            log.RecordTasting(challenge.Entries[0].Id, new Dictionary<Guid, int>(), startsAt.AddHours(1));
            log.RecordTasting(challenge.Entries[1].Id, new Dictionary<Guid, int>(), startsAt.AddHours(2));
            log.ChooseBetterDish(winner.Id, startsAt.AddHours(2));
            return log;
        });
    }
}
