using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Hospitality.Application.VenueCapacityEditing;
using Hospitality.Infrastructure.Persistence;
using Hospitality.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Hospitality.Tests.Integration.VenueCapacityEditing;

public class VenueCapacityEditingCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/hospitality/venues/mine/capacity";

    public VenueCapacityEditingCommandTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Owner_changes_the_capacity_of_their_venue_and_the_venue_of_another_owner_stays_as_it_was()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var response = await client.PutAsJsonAsync(Url, new ChangeHourlyCapacityDto(35));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.Venues.Single(venue => venue.Id == VenueSeed.Vidikovac.Id).HourlyCapacity.Should().Be(35);
        context.Venues.Single(venue => venue.Id == VenueSeed.PodrumWithoutCapacity.Id).HourlyCapacity
            .Should().Be(VenueSeed.PodrumWithoutCapacity.HourlyCapacity);
    }

    [Fact]
    public async Task Negative_capacity_is_rejected_and_the_stored_capacity_does_not_change()
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, "venue");

        var response = await client.PutAsJsonAsync(Url, new ChangeHourlyCapacityDto(-1));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.Venues.Single(venue => venue.Id == VenueSeed.Vidikovac.Id).HourlyCapacity
            .Should().Be(VenueSeed.Vidikovac.HourlyCapacity);
    }

    [Fact]
    public async Task User_without_a_venue_cannot_change_a_capacity_and_no_venue_changes()
    {
        var client = Factory.CreateClientFor(Guid.NewGuid(), "venue");

        var response = await client.PutAsJsonAsync(Url, new ChangeHourlyCapacityDto(35));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<HospitalityDbContext>();
        context.Venues.Single(venue => venue.Id == VenueSeed.Vidikovac.Id).HourlyCapacity
            .Should().Be(VenueSeed.Vidikovac.HourlyCapacity);
        context.Venues.Single(venue => venue.Id == VenueSeed.PodrumWithoutCapacity.Id).HourlyCapacity
            .Should().Be(VenueSeed.PodrumWithoutCapacity.HourlyCapacity);
    }

    [Fact]
    public async Task Visitor_without_an_account_cannot_change_a_capacity()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(Url, new ChangeHourlyCapacityDto(35));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("explorer")]
    [InlineData("administrator")]
    public async Task Only_a_venue_owner_changes_a_capacity(string role)
    {
        var client = Factory.CreateClientFor(VenueSeed.VidikovacOwner, role);

        var response = await client.PutAsJsonAsync(Url, new ChangeHourlyCapacityDto(35));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
