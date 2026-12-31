using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.FoodPlaceManagement;
using Games.Application.LocationChallenges;
using Games.Domain.FoodPlaces;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.FoodPlaceManagement;

public sealed class FoodPlaceManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/food-places";

    private static readonly CreateFoodPlaceDto Bakery = new(
        "Pekara Kod mosta", new LocationDto(45.2551, 19.8451), KitchenKind.Bakery, "Burek sa sirom",
        "Hrskav, sa mladim sirom.", [DishLabel.Hot, DishLabel.FromTheOven], ImageSeed.DishPhoto.Id);

    public FoodPlaceManagementCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_adds_a_food_place()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, Bakery, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var place = assertContext.FoodPlaces.Single(place => place.Id == id);
        place.Name.Should().Be(Bakery.Name);
        place.Kind.Should().Be(Bakery.Kind);
        place.Labels.Should().Equal(Bakery.Labels);
        place.PhotoId.Should().Be(Bakery.PhotoId);
    }

    [Fact]
    public async Task Food_place_with_a_single_label_is_refused()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PostAsJsonAsync(Url, Bakery with { Labels = [DishLabel.Hot] }, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.FoodPlaces.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_add_a_food_place(bool signedIn, HttpStatusCode expectedStatus)
    {
        var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Url, Bakery, JsonOptions);

        response.StatusCode.Should().Be(expectedStatus);
    }
}
