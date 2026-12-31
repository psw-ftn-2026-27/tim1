using FluentAssertions;
using Games.Contracts;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Games.Tests.Integration;

public sealed class GamesApiTests : BaseIntegrationTest
{
    public GamesApiTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Total_experience_points_are_the_sum_of_only_the_users_own_completed_challenges()
    {
        var expected = ChallengeCompletionSeed.All
            .Where(completion => completion.PlayerId == PlayerExplorationSeed.OldTownConqueror)
            .Sum(completion => completion.ExperiencePointsAwarded);
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var total = await api.GetTotalExperiencePointsAsync(PlayerExplorationSeed.OldTownConqueror);

        total.Should().Be(expected);
    }

    [Fact]
    public async Task User_without_completed_challenges_has_no_experience_points()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var total = await api.GetTotalExperiencePointsAsync(Guid.NewGuid());

        total.Should().Be(0);
    }

    [Fact]
    public async Task Venue_that_won_an_ended_gastro_challenge_gets_that_challenge()
    {
        var challenge = ReseedWithEndedGastroChallenge();
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var won = await api.GetWonGastroChallengesAsync(challenge.Entries[0].VenueId);

        var wonChallenge = won.Should().ContainSingle().Subject;
        wonChallenge.ChallengeId.Should().Be(challenge.Id);
        wonChallenge.Dish.Should().Be(challenge.Dish);
        wonChallenge.City.Should().Be(challenge.City);
        wonChallenge.EndedAt.Should().BeCloseTo(challenge.Period.EndsAt, TimeSpan.FromTicks(10));
    }

    [Fact]
    public async Task Venue_that_only_took_part_in_an_ended_gastro_challenge_gets_nothing()
    {
        var challenge = ReseedWithEndedGastroChallenge();
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var won = await api.GetWonGastroChallengesAsync(challenge.Entries[1].VenueId);

        won.Should().BeEmpty();
    }

    // Enough explorers for a winner compare the two dishes, and all of them choose the first one.
    private GastroChallenge ReseedWithEndedGastroChallenge()
    {
        var startsAt = DateTime.UtcNow.AddDays(-3);
        var center = new Location(44.8176, 20.4645);
        var challenge = new GastroChallenge("Najbolja čorba", "Čorba", "Beograd",
            new ChallengeArea(center, 1000), new ChallengePeriod(startsAt, startsAt.AddDays(2)));
        challenge.Enter(Guid.NewGuid(), Guid.NewGuid(), center,
            new DishOffer("Teleća čorba", "Sa domaćim hlebom", 410), ImageSeed.SkadarskaKucaDishPhoto.Id, startsAt);
        challenge.Enter(Guid.NewGuid(), Guid.NewGuid(), center,
            new DishOffer("Riblja čorba", "Od rečne ribe", 450), ImageSeed.KonakSirmijumDishPhoto.Id, startsAt);

        var logs = Enumerable.Range(0, GastroRankingCalculator.MinExplorers).Select(_ =>
        {
            var log = new TastingLog(challenge.Id, Guid.NewGuid());
            log.RecordTasting(challenge.Entries[0].Id, new Dictionary<Guid, int>(), startsAt.AddHours(1));
            log.RecordTasting(challenge.Entries[1].Id, new Dictionary<Guid, int>(), startsAt.AddHours(2));
            log.ChooseBetterDish(challenge.Entries[0].Id, startsAt.AddHours(2));
            return log;
        });
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, challenge, .. logs]);
        return challenge;
    }
}
