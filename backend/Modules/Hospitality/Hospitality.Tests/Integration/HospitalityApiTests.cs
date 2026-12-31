using FluentAssertions;
using Hospitality.Contracts;
using Hospitality.Domain.Venues;
using Hospitality.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hospitality.Tests.Integration;

public class HospitalityApiTests : BaseIntegrationTest
{
    private static readonly VenueInfoDto Vidikovac = new(
        VenueSeed.Vidikovac.Id,
        VenueSeed.VidikovacOwner,
        VenueSeed.Vidikovac.Name,
        VenueType.Restaurant,
        VenueSeed.Vidikovac.Address,
        VenueSeed.Vidikovac.Location.Latitude,
        VenueSeed.Vidikovac.Location.Longitude,
        VenueSeed.Vidikovac.HourlyCapacity);

    public HospitalityApiTests(HospitalityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venue_is_found_by_its_owner()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IHospitalityApi>();

        var venue = await api.GetVenueByOwnerAsync(VenueSeed.VidikovacOwner);

        venue.Should().Be(Vidikovac);
    }

    [Fact]
    public async Task User_without_a_venue_gets_none()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IHospitalityApi>();

        var venue = await api.GetVenueByOwnerAsync(Guid.NewGuid());

        venue.Should().BeNull();
    }

    [Fact]
    public async Task Venues_are_found_by_their_ids_and_unknown_ids_are_left_out()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IHospitalityApi>();

        var venues = await api.GetVenuesAsync([VenueSeed.Vidikovac.Id, Guid.NewGuid()]);

        venues.Should().Equal(Vidikovac);
    }

    [Fact]
    public async Task Venue_that_was_not_asked_for_is_not_returned()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IHospitalityApi>();

        var venues = await api.GetVenuesAsync([Guid.NewGuid()]);

        venues.Should().BeEmpty();
    }

    [Fact]
    public async Task All_venues_are_returned_with_their_owners()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IHospitalityApi>();

        var venues = await api.GetAllVenuesAsync();

        venues.Select(venue => venue.Id).Should().BeEquivalentTo(VenueSeed.All.Cast<Venue>().Select(venue => venue.Id));
        venues.Should().Contain(Vidikovac);
    }
}
