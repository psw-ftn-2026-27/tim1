using System.Net;
using System.Net.Http.Json;
using Exploration.Domain.TourExecutions;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Application.TravelViewing;
using Xunit;

namespace Social.Tests.Integration.TravelViewing;

/// <summary>
/// The statistics are composed from Exploration and Games, so these tests also seed those two
/// modules, with the modules' own seeds.
/// </summary>
public class TravelViewingQueryTests : BaseIntegrationTest
{
    public TravelViewingQueryTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All);
        Factory.Reseed<GamesDbContext>(GamesSeed.All);
    }

    [Fact]
    public async Task User_sees_statistics_of_only_their_own_tours_and_challenges()
    {
        var walks = TourExecutionSeed.All
            .Where(execution => execution.TouristId == WellKnownUsers.SecondExplorer)
            .ToList();
        var completions = ChallengeCompletionSeed.All
            .Where(completion => completion.PlayerId == WellKnownUsers.SecondExplorer)
            .ToList();
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var statistics = await client.GetFromJsonAsync<TravelStatisticsDto>(
            "/api/social/profiles/mine/travels", JsonOptions);

        statistics!.CompletedTourCount.Should().Be(walks
            .Where(execution => execution.Status == TourExecutionStatus.Completed)
            .Select(execution => execution.TourId).Distinct().Count());
        statistics.ReachedKeypointCount.Should().Be(walks
            .SelectMany(execution => execution.ReachedKeypoints)
            .Select(reached => reached.KeypointId).Distinct().Count());
        statistics.SolvedChallenges.Sum(challenge => challenge.Count).Should().Be(completions.Count);
        statistics.ExperienceByMonth.Sum(month => month.ExperiencePoints).Should().Be(
            completions.Sum(completion => completion.ExperiencePointsAwarded));
    }

    [Fact]
    public async Task Anonymous_user_cannot_see_travel_statistics()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/social/profiles/mine/travels");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
