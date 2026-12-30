using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using SkiaSharp;
using Xunit;

namespace Games.Tests.Integration.PostcardPhotos;

public class PostcardPhotoTests : BaseIntegrationTest
{
    private const string Url = "/api/games/postcards/photos";

    public PostcardPhotoTests(GamesApiFactory factory) : base(factory, PostcardSeed.PrivatePhoto) { }

    [Fact]
    public async Task An_uploaded_photo_is_stored_as_the_explorers_private_image()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        using var bitmap = new SKBitmap(new SKImageInfo(200, 200, SKColorType.Gray8, SKAlphaType.Opaque));
        bitmap.Erase(SKColors.SteelBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 90);
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(png.ToArray()), "file", "photo.png");

        using var response = await client.PostAsync(Url, form);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var photo = context.Images.Single(entry => entry.Id == id);
        photo.PostcardOwnerId.Should().Be(WellKnownUsers.Explorer);
        photo.StoredFileName.Should().EndWith(".webp");
        using var uploaded = await client.GetAsync($"{Url}/{id}");
        uploaded.StatusCode.Should().Be(HttpStatusCode.OK);
        (await uploaded.Content.ReadAsByteArrayAsync()).Should().NotBeEmpty();
    }

    [Fact]
    public async Task The_owner_can_load_their_private_photo()
    {
        using var owner = Factory.CreateClientFor(PostcardSeed.PhotoOwner, "explorer");

        using var response = await owner.GetAsync($"{Url}/{PostcardSeed.PrivatePhoto.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/webp");
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(GamesApiFactory.SeededImageContent);
    }

    [Theory]
    [InlineData("explorer", Url)]
    [InlineData("administrator", "/api/games/images")]
    public async Task A_private_photo_is_hidden_from_other_explorers_and_the_challenge_image_endpoint(
        string role, string url)
    {
        using var other = Factory.CreateClientFor(WellKnownUsers.Administrator, role);

        using var response = await other.GetAsync($"{url}/{PostcardSeed.PrivatePhoto.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
