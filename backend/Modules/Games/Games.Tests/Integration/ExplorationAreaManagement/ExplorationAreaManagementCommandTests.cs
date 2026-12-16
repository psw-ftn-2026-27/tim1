using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.ExplorationAreaManagement;
using Games.Application.LocationChallenges;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.ExplorationAreaManagement;

public sealed class ExplorationAreaManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/exploration-areas";

    private static readonly SaveExplorationAreaDto LimanRequest = new(
        "Liman", "Kej i parkovi Limana.", new LocationDto(45.2400, 19.8400), 700);

    public ExplorationAreaManagementCommandTests(GamesApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Administrator_creates_an_area_that_is_saved_as_a_draft()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var areaCountBefore = arrangeContext.ExplorationAreas.Count();

        var response = await client.PostAsJsonAsync(Url, LimanRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var createdId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Count().Should().Be(areaCountBefore + 1);
        var stored = assertContext.ExplorationAreas.Single(area => area.Id == createdId);
        stored.Name.Should().Be(LimanRequest.Name);
        stored.Description.Should().Be(LimanRequest.Description);
        stored.Boundary.Should().Be(new AreaBoundary(new Location(45.2400, 19.8400), 700));
        stored.Status.Should().Be(ExplorationAreaStatus.Draft);
    }

    [Fact]
    public async Task Area_with_a_radius_below_300_m_is_not_created()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var areaCountBefore = arrangeContext.ExplorationAreas.Count();

        var response = await client.PostAsJsonAsync(Url, LimanRequest with { RadiusMeters = 200 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Count().Should().Be(areaCountBefore);
    }

    [Fact]
    public async Task Administrator_changes_a_draft_area()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.DraftFortressArea;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", LimanRequest);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorationAreas.Single(area => area.Id == seeded.Id);
        stored.Name.Should().Be(LimanRequest.Name);
        stored.Description.Should().Be(LimanRequest.Description);
        stored.Boundary.Should().Be(new AreaBoundary(new Location(45.2400, 19.8400), 700));
    }

    [Fact]
    public async Task Published_area_cannot_be_changed()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.PublishedOldTownArea;

        var response = await client.PutAsJsonAsync($"{Url}/{seeded.Id}", LimanRequest);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorationAreas.Single(area => area.Id == seeded.Id);
        stored.Name.Should().Be(seeded.Name);
        stored.Boundary.Should().Be(seeded.Boundary);
    }

    [Fact]
    public async Task Administrator_publishes_a_draft_area_with_three_challenges_that_overlaps_no_published_area()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.DraftFortressArea;

        var response = await client.PostAsync($"{Url}/{seeded.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Single(area => area.Id == seeded.Id).Status
            .Should().Be(ExplorationAreaStatus.Published);
    }

    [Fact]
    public async Task Area_that_overlaps_a_published_area_is_not_published()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.DraftAreaOverlappingTheOldTown;

        var response = await client.PostAsync($"{Url}/{seeded.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Single(area => area.Id == seeded.Id).Status
            .Should().Be(ExplorationAreaStatus.Draft);
    }

    [Fact]
    public async Task Administrator_archives_a_published_area_noting_when_it_was_archived_and_its_challenges()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.PublishedOldTownArea;

        var response = await client.PostAsync($"{Url}/{seeded.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorationAreas.Single(area => area.Id == seeded.Id);
        stored.Status.Should().Be(ExplorationAreaStatus.Archived);
        stored.ArchivedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.ArchivedChallengeIds.Should().BeEquivalentTo(ExplorableChallengeSeed.All
            .Where(challenge => seeded.Boundary.Contains(challenge.Location))
            .Select(challenge => challenge.Id));
    }

    [Fact]
    public async Task Draft_area_cannot_be_archived()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.DraftFortressArea;

        var response = await client.PostAsync($"{Url}/{seeded.Id}/archive", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        var stored = assertContext.ExplorationAreas.Single(area => area.Id == seeded.Id);
        stored.Status.Should().Be(ExplorationAreaStatus.Draft);
        stored.ArchivedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(ExplorationAreaStatus.Draft)]
    [InlineData(ExplorationAreaStatus.Archived)]
    public async Task Administrator_deletes_a_draft_or_archived_area(ExplorationAreaStatus status)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = status == ExplorationAreaStatus.Draft
            ? ExplorationAreaSeed.DraftFortressArea
            : ExplorationAreaSeed.ArchivedOldTownArea;

        var response = await client.DeleteAsync($"{Url}/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Any(area => area.Id == seeded.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Published_area_cannot_be_deleted()
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var seeded = ExplorationAreaSeed.PublishedOldTownArea;

        var response = await client.DeleteAsync($"{Url}/{seeded.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Any(area => area.Id == seeded.Id).Should().BeTrue();
    }

    [Theory]
    [InlineData("update")]
    [InlineData("publish")]
    [InlineData("archive")]
    [InlineData("delete")]
    public async Task Area_that_does_not_exist_cannot_be_managed(string command)
    {
        var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var arrangeContext = Factory.CreateContext<GamesDbContext>();
        var areaCountBefore = arrangeContext.ExplorationAreas.Count();

        var response = await SendCommand(client, command, Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<GamesDbContext>();
        assertContext.ExplorationAreas.Count().Should().Be(areaCountBefore);
    }

    [Theory]
    [InlineData("create", false, HttpStatusCode.Unauthorized)]
    [InlineData("update", false, HttpStatusCode.Unauthorized)]
    [InlineData("publish", false, HttpStatusCode.Unauthorized)]
    [InlineData("archive", false, HttpStatusCode.Unauthorized)]
    [InlineData("delete", false, HttpStatusCode.Unauthorized)]
    [InlineData("create", true, HttpStatusCode.Forbidden)]
    [InlineData("update", true, HttpStatusCode.Forbidden)]
    [InlineData("publish", true, HttpStatusCode.Forbidden)]
    [InlineData("archive", true, HttpStatusCode.Forbidden)]
    [InlineData("delete", true, HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_manage_areas(string command, bool signedIn, HttpStatusCode expectedStatus)
    {
        var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();

        var response = await SendCommand(client, command, ExplorationAreaSeed.DraftFortressArea.Id);

        response.StatusCode.Should().Be(expectedStatus);
    }

    private static Task<HttpResponseMessage> SendCommand(HttpClient client, string command, Guid id)
    {
        return command switch
        {
            "create" => client.PostAsJsonAsync(Url, LimanRequest),
            "update" => client.PutAsJsonAsync($"{Url}/{id}", LimanRequest),
            "delete" => client.DeleteAsync($"{Url}/{id}"),
            _ => client.PostAsync($"{Url}/{id}/{command}", null)
        };
    }
}
