using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.GastroChallengeTasting;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.GastroChallengeTasting;

public sealed class GastroChallengeTastingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/gastro-challenges";

    public GastroChallengeTastingQueryTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Comparison_no_longer_waits_after_the_challenge_has_ended()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenge = GastroChallengeSeed.EndedWithTastings;

        var tastings = await client.GetFromJsonAsync<MyTastingsDto>($"{Url}/{challenge.Id}/tastings/mine", JsonOptions);

        tastings!.TastedEntryIds.Should().BeEquivalentTo(challenge.Entries.Select(entry => entry.Id));
        tastings.HasPendingComparison.Should().BeFalse();
    }

    // Hospitality chooses the IDs of the demo venues, so these entries cannot be fixed seeds.
    [Fact]
    public async Task Explorer_sees_the_two_dishes_that_wait_to_be_compared()
    {
        using var scope = Factory.Services.CreateScope();
        var hospitalityApi = scope.ServiceProvider.GetRequiredService<IHospitalityApi>();
        var firstVenue = (await hospitalityApi.GetVenueByOwnerAsync(DemoVenueOwners.SkadarskaKuca))!;
        var secondVenue = (await hospitalityApi.GetVenueByOwnerAsync(DemoVenueOwners.KonakSirmijum))!;
        var now = DateTime.UtcNow;
        var center = new Location(44.8176, 20.4645);
        var challenge = new GastroChallenge("Najbolja čorba", "Čorba", "Beograd",
            new ChallengeArea(center, 1000), new ChallengePeriod(now.AddDays(-1), now.AddDays(1)));
        challenge.Enter(DemoVenueOwners.SkadarskaKuca, firstVenue.Id, center,
            new DishOffer("Teleća čorba", "Sa domaćim hlebom", 410), ImageSeed.SkadarskaKucaDishPhoto.Id, now);
        challenge.Enter(DemoVenueOwners.KonakSirmijum, secondVenue.Id, center,
            new DishOffer("Riblja čorba", "Od rečne ribe", 450), ImageSeed.KonakSirmijumDishPhoto.Id, now);
        var log = new TastingLog(challenge.Id, WellKnownUsers.Explorer);
        log.RecordTasting(challenge.Entries[0].Id, new Dictionary<Guid, int>(), now.AddHours(-2));
        log.RecordTasting(challenge.Entries[1].Id, new Dictionary<Guid, int>(), now.AddHours(-1));
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge, log]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var comparison = await client.GetFromJsonAsync<PendingComparisonDto>(
            $"{Url}/{challenge.Id}/comparisons/pending", JsonOptions);

        comparison!.Obstacle.Should().BeNull();
        comparison.Dishes.Should().Equal(
            new ComparedDishDto(
                challenge.Entries[0].Id, "Teleća čorba", ImageSeed.SkadarskaKucaDishPhoto.Id, firstVenue.Name),
            new ComparedDishDto(
                challenge.Entries[1].Id, "Riblja čorba", ImageSeed.KonakSirmijumDishPhoto.Id, secondVenue.Name));
    }
}
