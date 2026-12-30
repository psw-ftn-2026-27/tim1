using FluentAssertions;
using Games.Contracts;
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
    public async Task Completed_challenges_are_only_the_users_own_with_their_kind_and_awarded_points()
    {
        var expected = ChallengeCompletionSeed.All
            .Where(completion => completion.PlayerId == PlayerExplorationSeed.OldTownConqueror)
            .OrderBy(completion => completion.CompletedAt)
            .Select(completion => (completion.ChallengeType.ToString(), completion.ExperiencePointsAwarded));
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var completed = await api.GetCompletedChallengesAsync(PlayerExplorationSeed.OldTownConqueror);

        completed.Select(challenge => (challenge.Type.ToString(), challenge.ExperiencePoints)).Should().Equal(expected);
    }

    [Fact]
    public async Task User_without_completed_challenges_has_no_experience_points()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var total = await api.GetTotalExperiencePointsAsync(Guid.NewGuid());

        total.Should().Be(0);
    }
}
