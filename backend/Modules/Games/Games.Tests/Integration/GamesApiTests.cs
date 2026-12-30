using FluentAssertions;
using Games.Contracts;
using Games.Tests.Integration.Seeds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration;

public sealed class GamesApiTests : BaseIntegrationTest
{
    public GamesApiTests(GamesApiFactory factory) : base(factory,
        PostcardSeed.ExplorersEarlierPostcard, PostcardSeed.ExplorersLatestPostcard, PostcardSeed.OtherExplorersPostcard,
        PostcardSeed.PrivatePhoto, PostcardSeed.PostcardWithPhoto) { }

    [Fact]
    public async Task Total_experience_points_are_the_sum_of_only_the_users_own_completed_challenges()
    {
        var expected = ChallengeCompletionSeed.All
            .Where(completion => completion.PlayerId == PlayerExplorationSeed.OldTownConqueror)
            .Sum(completion => completion.ExperiencePointsAwarded);
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var total = await api.GetTotalExperiencePointsAsync(PlayerExplorationSeed.OldTownConqueror);

        total.Should().Be(expected);
    }

    [Fact]
    public async Task Completed_challenges_are_only_the_users_own_with_their_kind_and_awarded_points()
    {
        var expected = ChallengeCompletionSeed.All
            .Where(completion => completion.PlayerId == PlayerExplorationSeed.OldTownConqueror)
            .OrderBy(completion => completion.CompletedAt)
            .Select(completion => (completion.ChallengeType.ToString(), completion.ExperiencePointsAwarded));
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var completed = await api.GetCompletedChallengesAsync(PlayerExplorationSeed.OldTownConqueror);

        completed.Select(challenge => (challenge.Type.ToString(), challenge.ExperiencePoints)).Should().Equal(expected);
    }

    [Fact]
    public async Task User_without_completed_challenges_has_no_experience_points()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var total = await api.GetTotalExperiencePointsAsync(Guid.NewGuid());

        total.Should().Be(0);
    }

    [Fact]
    public async Task Postcards_are_only_the_owners_own_with_the_latest_completed_tour_first()
    {
        var latest = PostcardSeed.ExplorersLatestPostcard;
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var postcards = await api.GetPostcardsAsync(WellKnownUsers.Explorer);

        postcards.Select(postcard => postcard.Id).Should().Equal(latest.Id, PostcardSeed.ExplorersEarlierPostcard.Id);
        postcards[0].Should().Be(new PostcardDto(latest.Id, latest.SessionId, latest.TourId, latest.TourName,
            latest.CompletedAt, false, latest.Crop.HorizontalOffset, latest.Crop.VerticalOffset, latest.Crop.Zoom,
            latest.Message.Text, PostcardFrame.Copper));
        postcards[1].FrameDesign.Should().BeNull();
    }

    [Fact]
    public async Task User_without_postcards_gets_an_empty_list()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var postcards = await api.GetPostcardsAsync(Guid.NewGuid());

        postcards.Should().BeEmpty();
    }

    [Fact]
    public async Task Photo_is_read_through_the_owners_postcard()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var postcards = await api.GetPostcardsAsync(PostcardSeed.PhotoOwner);
        var photo = await api.GetPostcardPhotoAsync(PostcardSeed.PhotoOwner, PostcardSeed.PostcardWithPhoto.Id);

        postcards.Should().ContainSingle().Which.HasPhoto.Should().BeTrue();
        photo!.Content.Should().Equal(GamesApiFactory.SeededImageContent);
        photo.ContentType.Should().Be("image/webp");
    }

    [Fact]
    public async Task There_is_no_photo_for_someone_elses_postcard_or_a_postcard_without_one()
    {
        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var someoneElses = await api.GetPostcardPhotoAsync(WellKnownUsers.Explorer, PostcardSeed.PostcardWithPhoto.Id);
        var withoutPhoto = await api.GetPostcardPhotoAsync(
            WellKnownUsers.Explorer, PostcardSeed.ExplorersLatestPostcard.Id);

        someoneElses.Should().BeNull();
        withoutPhoto.Should().BeNull();
    }
}
