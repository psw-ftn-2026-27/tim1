using Games.Domain.Images;
using Games.Domain.Postcards;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class PostcardSeed
{
    public static readonly Guid PhotoOwner = Guid.NewGuid();
    public static readonly Image PrivatePhoto = Image.ForPostcard(PhotoOwner, 200, 200, 1024);

    public static readonly Postcard PostcardWithPhoto = new(PhotoOwner, Guid.NewGuid(),
        Guid.NewGuid(), "Šetnja sa fotografijom", new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
        PrivatePhoto.Id, new PhotoCrop(0, 0, 1), new PostcardMessage(null));

    public static readonly Postcard ExplorersEarlierPostcard = new(WellKnownUsers.Explorer, Guid.NewGuid(),
        Guid.NewGuid(), "Ranija šetnja", new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
        null, new PhotoCrop(0, 0, 1), new PostcardMessage(null));

    public static readonly Postcard ExplorersLatestPostcard = new(WellKnownUsers.Explorer, Guid.NewGuid(),
        Guid.NewGuid(), "Kasnija šetnja", new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc),
        null, new PhotoCrop(0.3, -0.2, 2), new PostcardMessage("Pozdrav sa ture"), PostcardFrame.Copper);

    public static readonly Postcard OtherExplorersPostcard = new(WellKnownUsers.SecondExplorer, Guid.NewGuid(),
        Guid.NewGuid(), "Tuđa šetnja", new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc),
        null, new PhotoCrop(0, 0, 1), new PostcardMessage(null));
}
