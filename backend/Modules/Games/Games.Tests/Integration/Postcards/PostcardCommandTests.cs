using System.Net;
using System.Net.Http.Json;
using Exploration.Contracts;
using FluentAssertions;
using Games.Application.Postcards;
using Games.Domain.FrameCollections;
using Games.Domain.Postcards;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Games.Tests.Integration.Postcards;

public class PostcardCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/postcards";
    private static readonly SavePostcardDto NeutralDesign = new(null, 0, 0, 1, null);
    private readonly DemoTourScenario _tour = new(JsonOptions);

    public PostcardCommandTests(GamesApiFactory factory) : base(factory, PostcardSeed.PrivatePhoto) { }

    [Fact]
    public async Task Concurrent_saves_for_a_completed_session_keep_one_postcard_with_the_owners_photo()
    {
        var ownerId = PostcardSeed.PhotoOwner;
        using var owner = Factory.CreateClientFor(ownerId, "explorer");
        using var otherTab = Factory.CreateClientFor(ownerId, "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var sessionId = await _tour.CompleteAsync(owner, tourId);
        SeedFrame(ownerId, tourId);
        using var scope = Factory.Services.CreateScope();
        var exploration = scope.ServiceProvider.GetRequiredService<IExplorationApi>();
        var session = (await exploration.GetCompletedTourSessionAsync(ownerId, sessionId))!;
        var design = new SavePostcardDto(PostcardSeed.PrivatePhoto.Id, -0.3, 0.5, 2, "Pozdrav", PostcardFrame.Botanical);

        var saves = await Task.WhenAll(owner.PutAsJsonAsync($"{Url}/{sessionId}", design, JsonOptions),
            otherTab.PutAsJsonAsync($"{Url}/{sessionId}", design, JsonOptions));

        using var first = saves[0];
        using var second = saves[1];
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        var savedId = await first.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        (await second.Content.ReadFromJsonAsync<Guid>(JsonOptions)).Should().Be(savedId);
        using var context = Factory.CreateContext<GamesDbContext>();
        var postcard = context.Postcards.Single(entry => entry.SessionId == sessionId);
        postcard.Id.Should().Be(savedId);
        postcard.OwnerId.Should().Be(ownerId);
        postcard.TourId.Should().Be(tourId);
        postcard.TourName.Should().Be(session.TourName);
        postcard.CompletedAt.Should().Be(session.CompletedAt);
        postcard.PhotoId.Should().Be(design.PhotoId);
        postcard.Crop.HorizontalOffset.Should().Be(design.HorizontalOffset);
        postcard.Crop.VerticalOffset.Should().Be(design.VerticalOffset);
        postcard.Crop.Zoom.Should().Be(design.Zoom);
        postcard.Message.Text.Should().Be(design.Message);
        postcard.FrameDesign.Should().Be(design.FrameDesign);
    }

    [Fact]
    public async Task A_repeated_tour_can_have_a_postcard_with_neutral_artwork()
    {
        var ownerId = Guid.NewGuid();
        using var owner = Factory.CreateClientFor(ownerId, "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var firstSession = await _tour.CompleteAsync(owner, tourId);
        var secondSession = await _tour.CompleteAsync(owner, tourId);
        var frames = new FrameCollection(ownerId);
        frames.UnlockTourFrame(tourId);
        var previous = new Postcard(ownerId, firstSession, tourId, "Prva šetnja",
            DateTime.UtcNow, null, new PhotoCrop(0, 0, 1), new PostcardMessage(null));
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, frames, previous]);

        using var response = await owner.PutAsJsonAsync($"{Url}/{secondSession}", NeutralDesign, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var context = Factory.CreateContext<GamesDbContext>();
        var postcard = context.Postcards.Single(entry => entry.SessionId == secondSession);
        postcard.Id.Should().NotBe(previous.Id);
        postcard.PhotoId.Should().BeNull();
        context.Postcards.Any(entry => entry.Id == previous.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Saving_an_existing_postcard_updates_the_design_and_keeps_its_identity()
    {
        var ownerId = Guid.NewGuid();
        using var owner = Factory.CreateClientFor(ownerId, "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var sessionId = await _tour.CompleteAsync(owner, tourId);
        var frames = new FrameCollection(ownerId);
        frames.UnlockTourFrame(tourId);
        var saved = new Postcard(ownerId, sessionId, tourId, "Sačuvani naziv ture", DateTime.UtcNow,
            null, new PhotoCrop(0, 0, 1), new PostcardMessage(null), PostcardFrame.Walnut);
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, frames, saved]);
        var design = new SavePostcardDto(null, -1, 1, 3, "Novo sećanje", PostcardFrame.Airmail);

        using var response = await owner.PutAsJsonAsync($"{Url}/{sessionId}", design, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<Guid>(JsonOptions)).Should().Be(saved.Id);
        using var context = Factory.CreateContext<GamesDbContext>();
        var updated = context.Postcards.Single(entry => entry.SessionId == sessionId);
        updated.TourName.Should().Be(saved.TourName);
        updated.Crop.Should().Be(new PhotoCrop(design.HorizontalOffset, design.VerticalOffset, design.Zoom));
        updated.Message.Text.Should().Be(design.Message);
        updated.FrameDesign.Should().Be(design.FrameDesign);

        var reopened = await owner.GetFromJsonAsync<PostcardDto>($"{Url}/{sessionId}", JsonOptions);
        reopened!.FrameDesign.Should().Be(PostcardFrame.Airmail);
    }

    [Fact]
    public async Task A_frame_for_a_different_tour_does_not_unlock_the_postcard()
    {
        var ownerId = Guid.NewGuid();
        using var owner = Factory.CreateClientFor(ownerId, "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var sessionId = await _tour.CompleteAsync(owner, tourId);
        SeedFrame(ownerId, Guid.NewGuid());

        using var response = await owner.PutAsJsonAsync($"{Url}/{sessionId}", NeutralDesign, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Postcards.Any(entry => entry.SessionId == sessionId).Should().BeFalse();
    }

    [Fact]
    public async Task A_postcard_cannot_use_another_players_private_photo()
    {
        var ownerId = Guid.NewGuid();
        using var owner = Factory.CreateClientFor(ownerId, "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var sessionId = await _tour.CompleteAsync(owner, tourId);
        SeedFrame(ownerId, tourId);
        var design = NeutralDesign with { PhotoId = PostcardSeed.PrivatePhoto.Id };

        using var response = await owner.PutAsJsonAsync($"{Url}/{sessionId}", design, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Postcards.Any(entry => entry.SessionId == sessionId).Should().BeFalse();
    }

    [Fact]
    public async Task An_active_session_cannot_have_a_postcard_even_when_the_frame_is_unlocked()
    {
        var ownerId = Guid.NewGuid();
        using var owner = Factory.CreateClientFor(ownerId, "explorer");
        var tourId = await _tour.BuyAsync(owner);
        var sessionId = await _tour.StartAsync(owner, tourId);
        SeedFrame(ownerId, tourId);

        using var response = await owner.PutAsJsonAsync($"{Url}/{sessionId}", NeutralDesign, JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Postcards.Any(entry => entry.SessionId == sessionId).Should().BeFalse();
    }

    private void SeedFrame(Guid ownerId, Guid tourId)
    {
        var frames = new FrameCollection(ownerId);
        frames.UnlockTourFrame(tourId);
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, PostcardSeed.PrivatePhoto, frames]);
    }
}
