using System.Text.Json;
using System.Text.Json.Serialization;
using Games.Domain.Images;
using Games.Infrastructure.Images;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Shared.Infrastructure.Images;
using Shared.Tests;
using SkiaSharp;
using Xunit;

namespace Games.Tests.Integration;

/// <summary>
/// Besides the test database, Games' tests get their own image folder, so they never
/// touch a developer's real images. Like the database, it is reset before every test:
/// each seeded image gets a file with <see cref="SeededImageContent"/>.
/// </summary>
public sealed class GamesApiFactory : ExplorerApiFactory
{
    // A real image, because the secret restaurant cuts its photo; other photos are returned unchanged.
    // Only its edge is white, so a test can tell a part of it from the whole.
    public static readonly byte[] SeededImageContent = CreateImage(400, 300);

    private static readonly string ImagesRootFolder = Path.Combine(Path.GetTempPath(), "explorer-test-images-games");
    private static readonly string ImagesFolder = Path.Combine(ImagesRootFolder, ImageStorageAdapter.ModuleFolder);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting(LocalImageStorage.RootFolderKey, ImagesRootFolder);
    }

    public void ReseedImageFiles(IEnumerable<Image> images)
    {
        if (Directory.Exists(ImagesFolder))
        {
            Directory.Delete(ImagesFolder, recursive: true);
        }
        Directory.CreateDirectory(ImagesFolder);

        foreach (var image in images)
        {
            File.WriteAllBytes(Path.Combine(ImagesFolder, image.StoredFileName), SeededImageContent);
        }
    }

    private static byte[] CreateImage(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.White);
        bitmap.Erase(SKColors.SteelBlue, new SKRectI(20, 20, width - 20, height - 20));
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Webp, 85);
        return encoded.ToArray();
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<GamesApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly GamesApiFactory Factory;

    protected BaseIntegrationTest(GamesApiFactory factory, params object[] additionalSeeds)
    {
        Factory = factory;
        Factory.Reseed<GamesDbContext>([.. GamesSeed.All, .. additionalSeeds]);
        Factory.ReseedImageFiles([.. ImageSeed.All, .. additionalSeeds.OfType<Image>()]);
    }
}
