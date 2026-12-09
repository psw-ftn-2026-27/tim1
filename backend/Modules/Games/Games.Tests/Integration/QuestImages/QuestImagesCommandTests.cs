using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using SkiaSharp;
using Xunit;

namespace Games.Tests.Integration.QuestImages;

public sealed class QuestImagesCommandTests : BaseIntegrationTest
{
    public QuestImagesCommandTests(GamesApiFactory factory) : base(factory, QuestSeed.All) { }

    [Fact]
    public async Task An_author_uploads_a_photo_for_their_draft_quest()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quest = QuestSeed.CompleteDraft;
        using var bitmap = new SKBitmap(new SKImageInfo(200, 200, SKColorType.Gray8, SKAlphaType.Opaque));
        bitmap.Erase(SKColors.SteelBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        using var form = PhotoForm(data.ToArray());

        var response = await client.PostAsync($"/api/games/quests/{quest.Id}/photos", form);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var id = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Images.IgnoreQueryFilters().Single(photo => photo.Id == id);
        stored.QuestId.Should().Be(quest.Id);
        stored.SizeBytes.Should().BeGreaterThan(0);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Only_a_signed_in_explorer_can_upload_a_quest_photo(bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn
            ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
            : Factory.CreateClient();
        using var form = PhotoForm("photo"u8.ToArray());

        var response = await client.PostAsync($"/api/games/quests/{QuestSeed.CompleteDraft.Id}/photos", form);

        response.StatusCode.Should().Be(expected);
    }

    private static MultipartFormDataContent PhotoForm(byte[] bytes)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", "photo.png");
        return form;
    }
}
