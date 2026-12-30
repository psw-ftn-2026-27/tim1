using System.Net;
using System.Net.Http.Json;
using Exploration.Application.KeypointAvailabilityEditing;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Integration.KeypointAvailabilityEditing;

public class KeypointAvailabilityEditingCommandTests : BaseIntegrationTest
{
    private static readonly Guid DraftId = TourSeed.DraftWithKeypoints.Id;
    private static readonly Guid DraftKeypointId = TourSeed.DraftWithKeypoints.Keypoints[0].Id;
    private static readonly Guid TrailId = TourSeed.PublishedThreePointTrail.Id;
    private static readonly Guid TrailKeypointId = TourSeed.PublishedThreePointTrail.Keypoints[0].Id;

    public KeypointAvailabilityEditingCommandTests(ExplorationApiFactory factory) : base(factory) { }

    private static string AvailabilityUrl(Guid tourId, Guid keypointId) =>
        $"/api/exploration/tours/{tourId}/keypoints/{keypointId}/availability";

    private static AvailabilityDto WeekdayMornings() =>
        new(false, 25, [new OpeningIntervalDto(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(12, 0))],
            [new AvailabilityExceptionDto(new DateOnly(2027, 1, 7), null, null)]);

    [Fact]
    public async Task Author_sets_the_first_opening_hours_of_a_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync(AvailabilityUrl(DraftId, DraftKeypointId), WeekdayMornings());

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var availability = assertContext.AvailabilitySchedules.Single(schedule => schedule.TourId == DraftId)
            .Keypoints.Single(keypoint => keypoint.KeypointId == DraftKeypointId);
        availability.StayMinutes.Should().Be(25);
        availability.WeeklyHours.Should().ContainSingle(interval => interval.Day == DayOfWeek.Monday);
        availability.Exceptions.Should().ContainSingle(exception => exception.Closed);
    }

    [Fact]
    public async Task Author_replaces_the_opening_hours_of_a_keypoint()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PutAsJsonAsync(AvailabilityUrl(TrailId, TrailKeypointId), new AvailabilityDto(true, 5, [], []));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        var availability = assertContext.AvailabilitySchedules.Single(schedule => schedule.TourId == TrailId)
            .Keypoints.Single(keypoint => keypoint.KeypointId == TrailKeypointId);
        availability.AlwaysOpen.Should().BeTrue();
        availability.WeeklyHours.Should().BeEmpty();
    }

    [Fact]
    public async Task Overlapping_opening_hours_are_not_stored()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var overlapping = new AvailabilityDto(false, 0, [
            new OpeningIntervalDto(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(15, 0)),
            new OpeningIntervalDto(DayOfWeek.Monday, new TimeOnly(12, 0), new TimeOnly(18, 0))], []);

        var response = await client.PutAsJsonAsync(AvailabilityUrl(DraftId, DraftKeypointId), overlapping);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.AvailabilitySchedules.Any(schedule => schedule.TourId == DraftId).Should().BeFalse();
    }

    [Fact]
    public async Task Explorer_cannot_set_the_opening_hours_of_another_authors_tour()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

        var response = await client.PutAsJsonAsync(AvailabilityUrl(DraftId, DraftKeypointId), WeekdayMornings());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<ExplorationDbContext>();
        assertContext.AvailabilitySchedules.Any(schedule => schedule.TourId == DraftId).Should().BeFalse();
    }

    [Fact]
    public async Task Anonymous_user_cannot_set_opening_hours()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync(AvailabilityUrl(DraftId, DraftKeypointId), WeekdayMornings());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
