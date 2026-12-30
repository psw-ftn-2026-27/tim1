using System.Net;
using System.Net.Http.Json;
using Exploration.Application.KeypointAvailabilityEditing;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeypointAvailabilityEditing;

public class KeypointAvailabilityEditingQueryTests : BaseIntegrationTest
{
    private static readonly Guid TrailId = TourSeed.PublishedThreePointTrail.Id;

    public KeypointAvailabilityEditingQueryTests(ExplorationApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Author_sees_every_keypoint_in_order_and_those_without_hours_as_always_open()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var keypoints = (await client.GetFromJsonAsync<List<KeypointAvailabilityDto>>(
            $"/api/exploration/tours/{TrailId}/availability", JsonOptions))!;

        keypoints.Select(keypoint => keypoint.KeypointId).Should()
            .Equal(TourSeed.PublishedThreePointTrail.Keypoints.Select(keypoint => keypoint.Id));
        var saved = AvailabilityScheduleSeed.ThreePointTrailWithFirstKeypointHours.Keypoints[0];
        keypoints[0].Availability.AlwaysOpen.Should().BeFalse();
        keypoints[0].Availability.StayMinutes.Should().Be(saved.StayMinutes);
        keypoints[0].Availability.WeeklyHours.Should().HaveCount(saved.WeeklyHours.Count);
        keypoints.Skip(1).Should().OnlyContain(keypoint => keypoint.Availability.AlwaysOpen && keypoint.Availability.StayMinutes == 0);
    }

    [Fact]
    public async Task Explorer_cannot_see_the_opening_hours_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.GetAsync($"/api/exploration/tours/{TrailId}/availability");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
