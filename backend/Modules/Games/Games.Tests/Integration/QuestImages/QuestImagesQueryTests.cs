using System.Net;
using FluentAssertions;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestImages;

public sealed class QuestImagesQueryTests : BaseIntegrationTest
{
    public QuestImagesQueryTests(GamesApiFactory factory) : base(factory, QuestSeed.All) { }

    [Fact]
    public async Task A_quest_photo_is_unavailable_from_the_standalone_image_endpoint()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.GetAsync($"/api/games/images/{QuestSeed.ClockPhoto.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_author_can_read_a_photo_of_their_quest()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quest = QuestSeed.CompleteDraft;
        var photo = QuestSeed.ClockPhoto;

        var response = await client.GetAsync($"/api/games/quests/{quest.Id}/photos/{photo.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        bytes.Should().Equal(GamesApiFactory.SeededImageContent);
    }

    [Fact]
    public async Task An_explorer_cannot_read_another_authors_quest_photo()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quest = QuestSeed.AnotherAuthorsDraft;
        var photo = QuestSeed.AnotherAuthorsPhoto;

        var response = await client.GetAsync($"/api/games/quests/{quest.Id}/photos/{photo.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
