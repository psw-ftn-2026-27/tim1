using System.Net;
using System.Net.Http.Json;
using Exploration.Application.KeypointVenueLinking;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Hospitality.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeypointVenueLinking;

public sealed class KeypointVenueLinkingCommandTests : BaseIntegrationTest
{
    private static readonly Guid DraftId = TourSeed.DraftWithKeypoints.Id;
    private static readonly Guid DraftKeypointId = TourSeed.DraftWithKeypoints.Keypoints[0].Id;
    private static readonly Guid LinkedId = TourSeed.DraftWithLinkedVenue.Id;
    private static readonly Guid LinkedKeypointId = TourSeed.DraftWithLinkedVenue.Keypoints[0].Id;

    public KeypointVenueLinkingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    private static string VenueUrl(Guid tourId, Guid keypointId) =>
        $"/api/exploration/tours/{tourId}/keypoints/{keypointId}/venue";

    [Fact]
    public async Task Author_links_a_keypoint_to_a_premium_venue_and_the_link_is_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var venueId = await DemoVenueIdAsync(DemoVenueOwners.SkadarskaKuca);

        var response = await client.PutAsJsonAsync(VenueUrl(DraftId, DraftKeypointId), new LinkKeypointToVenueDto(venueId));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        StoredVenueId(DraftId, DraftKeypointId).Should().Be(venueId);
    }

    [Fact]
    public async Task Venue_whose_owner_has_no_premium_is_not_linked()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var venueId = await DemoVenueIdAsync(DemoVenueOwners.KonakSirmijum);

        var response = await client.PutAsJsonAsync(VenueUrl(DraftId, DraftKeypointId), new LinkKeypointToVenueDto(venueId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        StoredVenueId(DraftId, DraftKeypointId).Should().BeNull();
    }

    [Fact]
    public async Task Venue_that_does_not_exist_is_not_linked()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync(VenueUrl(DraftId, DraftKeypointId), new LinkKeypointToVenueDto(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredVenueId(DraftId, DraftKeypointId).Should().BeNull();
    }

    [Fact]
    public async Task Explorer_cannot_link_a_keypoint_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");
        var venueId = await DemoVenueIdAsync(DemoVenueOwners.SkadarskaKuca);

        var response = await client.PutAsJsonAsync(VenueUrl(DraftId, DraftKeypointId), new LinkKeypointToVenueDto(venueId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredVenueId(DraftId, DraftKeypointId).Should().BeNull();
    }

    [Fact]
    public async Task Anonymous_user_cannot_link_a_keypoint_to_a_venue()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(VenueUrl(DraftId, DraftKeypointId), new LinkKeypointToVenueDto(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("venue")]
    [InlineData("administrator")]
    public async Task Only_an_explorer_can_link_a_keypoint_to_a_venue(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.PutAsJsonAsync(VenueUrl(DraftId, DraftKeypointId), new LinkKeypointToVenueDto(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Author_unlinks_a_keypoint_and_the_link_is_removed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.DeleteAsync(VenueUrl(LinkedId, LinkedKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        StoredVenueId(LinkedId, LinkedKeypointId).Should().BeNull();
    }

    [Fact]
    public async Task Explorer_cannot_unlink_a_keypoint_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.DeleteAsync(VenueUrl(LinkedId, LinkedKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        StoredVenueId(LinkedId, LinkedKeypointId).Should().Be(TourSeed.DraftWithLinkedVenue.Keypoints[0].VenueId);
    }

    [Fact]
    public async Task Anonymous_user_cannot_unlink_a_keypoint_from_its_venue()
    {
        var client = Factory.CreateClient();

        var response = await client.DeleteAsync(VenueUrl(LinkedId, LinkedKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("venue")]
    [InlineData("administrator")]
    public async Task Only_an_explorer_can_unlink_a_keypoint_from_its_venue(string role)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.DeleteAsync(VenueUrl(LinkedId, LinkedKeypointId));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Hospitality chooses the ID of a demo venue, so the test asks for it by its owner.
    private async Task<Guid> DemoVenueIdAsync(Guid ownerId)
    {
        using var scope = Factory.Services.CreateScope();
        var venue = await scope.ServiceProvider.GetRequiredService<IHospitalityApi>().GetVenueByOwnerAsync(ownerId);
        return venue!.Id;
    }

    private Guid? StoredVenueId(Guid tourId, Guid keypointId)
    {
        using var context = Factory.CreateContext<ExplorationDbContext>();
        return context.Tours.Single(tour => tour.Id == tourId).Keypoints.Single(keypoint => keypoint.Id == keypointId).VenueId;
    }
}
