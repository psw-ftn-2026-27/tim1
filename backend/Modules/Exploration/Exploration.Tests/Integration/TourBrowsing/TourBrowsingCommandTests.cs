using System.Net;
using System.Net.Http.Json;
using Exploration.Application.TourBrowsing;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.TourBrowsing;

public class TourBrowsingCommandTests : BaseIntegrationTest
{
    private const string LocationSearchUrl = "/api/exploration/tours/location-searches";

    public TourBrowsingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Search_with_a_point_and_radius_records_the_user_the_parameters_and_the_number_of_tours_found_by_the_server()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new TourSearchDto
        {
            Difficulties = [TourDifficulty.Moderate, TourDifficulty.Hard],
            MinLength = 3,
            CenterLatitude = 45.2517,
            CenterLongitude = 19.8369,
            RadiusKm = 1
        };
        Tour[] expectedTours = [TourSeed.PublishedVineyards, TourSeed.PublishedMonasteries];
        var beforeSearch = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync(LocationSearchUrl, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<ExplorationDbContext>();
        var stored = context.LocationSearches.Single(search => search.UserId == WellKnownUsers.Explorer);
        stored.SearchedAt.Should().BeOnOrAfter(beforeSearch);
        stored.Area.Center.Should().Be(new Coordinate(45.2517, 19.8369));
        stored.Area.RadiusKm.Should().Be(1);
        stored.Criteria.Difficulties.Should().Equal(TourDifficulty.Moderate, TourDifficulty.Hard);
        stored.Criteria.MinLength.Should().Be(3);
        stored.Criteria.MaxLength.Should().BeNull();
        stored.ResultCount.Should().Be(expectedTours.Length);
    }

    [Fact]
    public async Task Search_record_with_a_radius_that_is_not_positive_is_rejected_and_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var request = new TourSearchDto { CenterLatitude = 45.2517, CenterLongitude = 19.8369, RadiusKm = 0 };
        using var arrangeContext = Factory.CreateContext<ExplorationDbContext>();
        var searchCountBefore = arrangeContext.LocationSearches.Count();

        var response = await client.PostAsJsonAsync(LocationSearchUrl, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.LocationSearches.Count().Should().Be(searchCountBefore);
    }

    [Fact]
    public async Task Anonymous_visitor_cannot_record_a_location_search()
    {
        var client = Factory.CreateClient();
        var request = new TourSearchDto { CenterLatitude = 45.2517, CenterLongitude = 19.8369, RadiusKm = 1 };

        var response = await client.PostAsJsonAsync(LocationSearchUrl, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_record_a_location_search()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var request = new TourSearchDto { CenterLatitude = 45.2517, CenterLongitude = 19.8369, RadiusKm = 1 };

        var response = await client.PostAsJsonAsync(LocationSearchUrl, request, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
