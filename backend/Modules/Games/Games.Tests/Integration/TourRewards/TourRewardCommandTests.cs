using System.Net;
using System.Net.Http.Json;
using Exploration.Contracts;
using FluentAssertions;
using Games.Application.TourRewards;
using Games.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.TourRewards;

public class TourRewardCommandTests : BaseIntegrationTest
{
    private const string RewardsUrl = "/api/games/tour-rewards";
    private readonly DemoTourScenario _tour = new(JsonOptions);

    public TourRewardCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Concurrent_claims_from_two_completions_return_one_reward_for_the_first_completion()
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");
        using var otherTab = Factory.CreateClientFor(playerId, "explorer");
        var tourId = await _tour.BuyAsync(client);
        var firstCompletion = await _tour.CompleteAsync(client, tourId);
        var secondCompletion = await _tour.CompleteAsync(client, tourId);
        using var scope = Factory.Services.CreateScope();
        var exploration = scope.ServiceProvider.GetRequiredService<IExplorationApi>();
        var secondSession = await exploration.GetCompletedTourSessionAsync(playerId, secondCompletion);
        var before = await client.GetFromJsonAsync<TourRewardStatusDto>(
            $"{RewardsUrl}/{secondCompletion}", JsonOptions);
        before!.ClaimableExperiencePoints.Should().Be(20);
        before.Reward.Should().BeNull();
        before.CompletedAt.Should().Be(secondSession!.CompletedAt);

        var responses = await Task.WhenAll(
            client.PostAsync($"{RewardsUrl}/{secondCompletion}/claim", null),
            otherTab.PostAsync($"{RewardsUrl}/{firstCompletion}/claim", null));

        var expected = new TourRewardDto(tourId, firstCompletion, 20);
        foreach (var result in responses)
        {
            using var response = result;
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await response.Content.ReadFromJsonAsync<TourRewardDto>(JsonOptions)).Should().Be(expected);
        }

        var after = await client.GetFromJsonAsync<TourRewardStatusDto>(
            $"{RewardsUrl}/{secondCompletion}", JsonOptions);
        after!.Reward.Should().Be(expected);
        after.ClaimableExperiencePoints.Should().BeNull();

        using var context = Factory.CreateContext<GamesDbContext>();
        var progress = context.PlayerProgresses.Single(entry => entry.PlayerId == playerId);
        progress.TourRewards.Should().ContainSingle(reward =>
            reward.TourId == tourId && reward.FirstCompletedSessionId == firstCompletion
                                    && reward.ExperiencePointsAwarded == 20);
        var collection = context.FrameCollections.Single(entry => entry.PlayerId == playerId);
        collection.TourFrames.Should().ContainSingle(frame => frame.TourId == tourId);
    }

    [Fact]
    public async Task Another_players_completed_session_cannot_award_progress_or_a_frame()
    {
        using var owner = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var completion = await _tour.CompleteAsync(owner, tourId);
        var otherPlayerId = Guid.NewGuid();
        using var otherPlayer = Factory.CreateClientFor(otherPlayerId, "explorer");

        using var response = await otherPlayer.PostAsync($"{RewardsUrl}/{completion}/claim", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.PlayerProgresses.Any(entry => entry.PlayerId == otherPlayerId).Should().BeFalse();
        context.FrameCollections.Any(entry => entry.PlayerId == otherPlayerId).Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_unfinished_session_cannot_award_progress_or_a_frame(bool abandon)
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");
        var tourId = await _tour.BuyAsync(client);
        var sessionId = await _tour.StartAsync(client, tourId);
        if (abandon)
        {
            await _tour.AbandonAsync(client, sessionId);
        }

        using var response = await client.PostAsync($"{RewardsUrl}/{sessionId}/claim", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.PlayerProgresses.Any(entry => entry.PlayerId == playerId).Should().BeFalse();
        context.FrameCollections.Any(entry => entry.PlayerId == playerId).Should().BeFalse();
    }

    [Fact]
    public async Task An_anonymous_visitor_cannot_claim_a_reward()
    {
        using var client = Factory.CreateClient();

        using var response = await client.PostAsync($"{RewardsUrl}/{Guid.Empty}/claim", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_administrator_cannot_claim_a_reward()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        using var response = await client.PostAsync($"{RewardsUrl}/{Guid.Empty}/claim", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
