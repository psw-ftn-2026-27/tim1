using System.Net.Http.Json;
using Exploration.Application.KeypointVenueLinking;
using Exploration.Domain.Tours;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeypointVenueLinking;

public sealed class KeypointVenueLinkingQueryTests : BaseIntegrationTest
{
    public KeypointVenueLinkingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Venues_offered_for_linking_include_a_premium_venue_and_leave_out_a_venue_without_premium()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var premiumVenue = await DemoVenueAsync(DemoVenueOwners.SkadarskaKuca);
        var freeVenue = await DemoVenueAsync(DemoVenueOwners.KonakSirmijum);

        var venues = await client.GetFromJsonAsync<List<PremiumVenueDto>>(
            $"/api/exploration/tours/{TourSeed.DraftWithKeypoints.Id}/premium-venues", JsonOptions);

        venues.Should().ContainEquivalentOf(new PremiumVenueDto(
            premiumVenue.Id, premiumVenue.Name, premiumVenue.Type.ToString(), premiumVenue.Address));
        venues.Should().NotContain(venue => venue.Id == freeVenue.Id);
    }

    // Hospitality chooses the ID of a demo venue, so this linked tour cannot be a fixed seed.
    [Fact]
    public async Task Linked_keypoint_returns_the_name_of_its_venue()
    {
        var venue = await DemoVenueAsync(DemoVenueOwners.SkadarskaKuca);
        var tour = new Tour(WellKnownUsers.Explorer, "Skadarlijski ručak", "Kratak opis ture sa ručkom.", TourDifficulty.Easy, ["hrana"], new GroupSize(1, 10));
        tour.AddKeypoint("Ručak", "Tačka u lokalu.", ImageSeed.LinkedVenueKeypointPhoto.Id, null, false, new Coordinate(venue.Latitude, venue.Longitude));
        tour.LinkKeypointToVenue(tour.Keypoints[0].Id, venue.Id, true);
        Factory.Reseed<ExplorationDbContext>([.. ExplorationSeed.All, tour]);
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var linked = await client.GetFromJsonAsync<LinkedVenueDto>(
            $"/api/exploration/tours/{tour.Id}/keypoints/{tour.Keypoints[0].Id}/venue", JsonOptions);

        linked.Should().Be(new LinkedVenueDto(venue.Name, venue.Type.ToString(), venue.Address));
    }

    private async Task<VenueInfoDto> DemoVenueAsync(Guid ownerId)
    {
        using var scope = Factory.Services.CreateScope();
        var venue = await scope.ServiceProvider.GetRequiredService<IHospitalityApi>().GetVenueByOwnerAsync(ownerId);
        return venue!;
    }
}
