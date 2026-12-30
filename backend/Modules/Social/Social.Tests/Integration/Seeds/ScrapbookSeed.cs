using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Domain.Scrapbooks;

namespace Social.Tests.Integration.Seeds;

/// <summary>
/// The postcards come from the seeds of Games. The scrapbook without the photo is not in
/// <see cref="All"/>, because it belongs to the same user as the one with it.
/// </summary>
internal static class ScrapbookSeed
{
    public static readonly Scrapbook ExplorersWithLatestPostcard = new(WellKnownUsers.Explorer);
    public static readonly Scrapbook PhotoOwnersWithPhoto = new(PostcardSeed.PhotoOwner);
    public static readonly Scrapbook PhotoOwnersAfterPhotoRemoval = new(PostcardSeed.PhotoOwner);

    static ScrapbookSeed()
    {
        ExplorersWithLatestPostcard.Arrange(
            [new ScrapbookPostcard(PostcardSeed.ExplorersLatestPostcard.Id, new Placement(1, 30, 40, -5, 1))],
            [new ScrapbookNote("Najlepši vidikovac", NoteColor.Pink, new Placement(1, 70, 20, 3.5, 2))],
            [new ScrapbookSticker(StickerKind.Tent, new Placement(8, 50, 50, 0, 1))],
            [PostcardSeed.ExplorersLatestPostcard.Id, PostcardSeed.ExplorersEarlierPostcard.Id]);

        PhotoOwnersWithPhoto.Arrange(
            [new ScrapbookPostcard(PostcardSeed.PostcardWithPhoto.Id, new Placement(2, 50, 50, 0, 1))],
            [],
            [],
            [PostcardSeed.PostcardWithPhoto.Id]);

        PhotoOwnersAfterPhotoRemoval.Arrange(
            [new ScrapbookPostcard(PostcardSeed.PostcardWithPhoto.Id, new Placement(2, 50, 50, 0, 1))],
            [],
            [],
            [PostcardSeed.PostcardWithPhoto.Id]);
        PhotoOwnersAfterPhotoRemoval.Arrange([], [], [], [PostcardSeed.PostcardWithPhoto.Id]);
    }

    public static Scrapbook[] All => [ExplorersWithLatestPostcard, PhotoOwnersWithPhoto];
}
