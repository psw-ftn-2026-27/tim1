using Shared.Tests;
using Social.Domain.Blogs;

namespace Social.Tests.Integration.Seeds;

internal static class BlogSeed
{
    public static readonly Blog FortressImpressions = new(WellKnownUsers.Explorer, "Utisci sa tvrđave", "Obilazak Petrovaradinske tvrđave ostavio je snažan utisak: podzemne galerije, Sahat kula i pogled na Dunav.", [ImageSeed.OldFortressPhotoOnDraft.Id, ImageSeed.FortressGatePhotoOnDraft.Id]);
    public static readonly Blog CityNotes = new(WellKnownUsers.Explorer, "Beleške iz grada", "Kratke beleške sa šetnje centrom grada.", []);
    public static readonly Blog SecondExplorersDiary = new(WellKnownUsers.SecondExplorer, "Tuđi dnevnik", "Beleške drugog autora, vidljive samo njemu.", []);
    public static readonly Blog PublishedRiverbank;
    public static readonly Blog CommentedMuseumVisit;
    public static readonly Blog PublishedSecondExplorersTrail;
    public static readonly Blog CommentedArchivedFestival;
    public static readonly Blog VotedLakeShore;
    public static readonly Blog CommentedByDemoUsersBridge;
    public static readonly Blog PublishedDemoExplorersMarket;

    static BlogSeed()
    {
        PublishedRiverbank = new(WellKnownUsers.Explorer, "Zalasci na keju", "Fotografije i utisci sa večernje šetnje novosadskim kejom.", [ImageSeed.RiverbankPhotoOnPublishedBlog.Id]);
        PublishedRiverbank.Publish();

        CommentedMuseumVisit = new(WellKnownUsers.Explorer, "Poseta muzeju", "Utisci sa stalne postavke Muzeja Vojvodine.", []);
        CommentedMuseumVisit.Publish();
        CommentedMuseumVisit.AddComment(WellKnownUsers.Administrator, "Odlična preporuka!");

        PublishedSecondExplorersTrail = new(WellKnownUsers.SecondExplorer, "Staza kroz Fruškogorje", "Opis planinarske staze kroz Fruškogoru.", []);
        PublishedSecondExplorersTrail.Publish();

        CommentedArchivedFestival = new(WellKnownUsers.Explorer, "Festival na tvrđavi", "Utisci sa prošlogodišnjeg festivala na Petrovaradinskoj tvrđavi.", [ImageSeed.FestivalPhotoOnArchivedBlog.Id]);
        CommentedArchivedFestival.Publish();
        CommentedArchivedFestival.AddComment(WellKnownUsers.Administrator, "Sjajna atmosfera!");
        CommentedArchivedFestival.Archive();

        VotedLakeShore = new(WellKnownUsers.Explorer, "Obala jezera", "Utisci sa šetnje obalom Palićkog jezera.", []);
        VotedLakeShore.Publish();
        VotedLakeShore.Vote(WellKnownUsers.Administrator, VoteType.Upvote);
        VotedLakeShore.Vote(WellKnownUsers.SecondExplorer, VoteType.Upvote);
        VotedLakeShore.Vote(WellKnownUsers.Explorer, VoteType.Downvote);

        CommentedByDemoUsersBridge = new(WellKnownUsers.Explorer, "Most slobode", "Utisci sa šetnje preko Mosta slobode.", []);
        CommentedByDemoUsersBridge.Publish();
        CommentedByDemoUsersBridge.AddComment(DemoUsers.Explorer, "Prelep pogled sa mosta!");
        CommentedByDemoUsersBridge.AddComment(DemoUsers.SecondExplorer, "Slažem se, posebno uveče.");

        PublishedDemoExplorersMarket = new(DemoUsers.Explorer, "Subota na pijaci", "Domaći sir, med i razgovor sa prodavcima.", []);
        PublishedDemoExplorersMarket.Publish();
    }

    public static Blog[] All => [FortressImpressions, CityNotes, SecondExplorersDiary, PublishedRiverbank, CommentedMuseumVisit, PublishedSecondExplorersTrail, CommentedArchivedFestival, VotedLakeShore, CommentedByDemoUsersBridge, PublishedDemoExplorersMarket];
}
