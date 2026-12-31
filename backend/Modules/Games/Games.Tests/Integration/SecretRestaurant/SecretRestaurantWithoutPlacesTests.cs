using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.SecretRestaurant;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SecretRestaurant;

/// <summary>One place too few for the game.</summary>
public sealed class SecretRestaurantWithoutPlacesTests : BaseIntegrationTest
{
    public SecretRestaurantWithoutPlacesTests(GamesApiFactory factory) : base(factory, FoodPlaceSeed.All[1..]) { }

    [Fact]
    public async Task Game_is_not_offered()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var today = await client.GetFromJsonAsync<SecretRestaurantDto>(
            "/api/games/secret-restaurant/today", JsonOptions);

        today!.IsAvailable.Should().BeFalse();
        today.Places.Should().BeEmpty();
    }

    [Fact]
    public async Task Game_cannot_be_started()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync("/api/games/secret-restaurant/today/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.GuessingRounds.Should().BeEmpty();
    }
}
