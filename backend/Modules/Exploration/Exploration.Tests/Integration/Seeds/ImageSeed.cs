using Exploration.Domain.Images;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class ImageSeed
{
    public static readonly Image DraftFirstKeypointPhoto;
    public static readonly Image DraftSecondKeypointPhoto;
    public static readonly Image LinkedVenueKeypointPhoto;
    public static readonly Image RiversideStartPhoto;
    public static readonly Image RiversideEndPhoto;
    public static readonly Image VineyardsStartPhoto;
    public static readonly Image VineyardsEndPhoto;
    public static readonly Image MonasteriesStartPhoto;
    public static readonly Image MonasteriesEndPhoto;
    public static readonly Image LakesideStartPhoto;
    public static readonly Image LakesideEndPhoto;
    public static readonly Image UnregisteredStartPhoto;
    public static readonly Image UnregisteredEndPhoto;
    public static readonly Image OrchardsStartPhoto;
    public static readonly Image OrchardsEndPhoto;
    public static readonly Image IronGateStartPhoto;
    public static readonly Image IronGateEndPhoto;
    public static readonly Image BelgradeFortressStartPhoto;
    public static readonly Image BelgradeFortressEndPhoto;
    public static readonly Image TrailFirstPhoto;
    public static readonly Image TrailSecondPhoto;
    public static readonly Image TrailThirdPhoto;
    public static readonly Image SoldTrailFirstPhoto;
    public static readonly Image SoldTrailSecondPhoto;
    public static readonly Image SoldTrailThirdPhoto;
    public static readonly Image VenueTrailFirstPhoto;
    public static readonly Image VenueTrailSecondPhoto;
    public static readonly Image VenueTrailThirdPhoto;
    public static readonly Image SecondExplorersReviewPhoto;
    public static readonly Image ExplorersUnattachedImage = new(WellKnownUsers.Explorer, 800, 600, 1000);
    public static readonly Image SecondExplorersUnattachedImage = new(WellKnownUsers.SecondExplorer, 800, 600, 1000);
    public static readonly Image ExpiredUnattachedImage = new(WellKnownUsers.Explorer, 800, 600, 1000, DateTime.UtcNow.AddHours(-30));

    static ImageSeed()
    {
        DraftFirstKeypointPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        DraftFirstKeypointPhoto.Attach(WellKnownUsers.Explorer);

        DraftSecondKeypointPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        DraftSecondKeypointPhoto.Attach(WellKnownUsers.Explorer);

        LinkedVenueKeypointPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        LinkedVenueKeypointPhoto.Attach(WellKnownUsers.Explorer);

        RiversideStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        RiversideStartPhoto.Attach(WellKnownUsers.Explorer);

        RiversideEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        RiversideEndPhoto.Attach(WellKnownUsers.Explorer);

        VineyardsStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VineyardsStartPhoto.Attach(WellKnownUsers.Explorer);

        VineyardsEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VineyardsEndPhoto.Attach(WellKnownUsers.Explorer);

        MonasteriesStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        MonasteriesStartPhoto.Attach(WellKnownUsers.Explorer);

        MonasteriesEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        MonasteriesEndPhoto.Attach(WellKnownUsers.Explorer);

        LakesideStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        LakesideStartPhoto.Attach(WellKnownUsers.Explorer);

        LakesideEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        LakesideEndPhoto.Attach(WellKnownUsers.Explorer);

        UnregisteredStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        UnregisteredStartPhoto.Attach(WellKnownUsers.Explorer);

        UnregisteredEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        UnregisteredEndPhoto.Attach(WellKnownUsers.Explorer);

        OrchardsStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        OrchardsStartPhoto.Attach(WellKnownUsers.Explorer);

        OrchardsEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        OrchardsEndPhoto.Attach(WellKnownUsers.Explorer);

        IronGateStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        IronGateStartPhoto.Attach(WellKnownUsers.Explorer);

        IronGateEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        IronGateEndPhoto.Attach(WellKnownUsers.Explorer);

        BelgradeFortressStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        BelgradeFortressStartPhoto.Attach(WellKnownUsers.Explorer);

        BelgradeFortressEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        BelgradeFortressEndPhoto.Attach(WellKnownUsers.Explorer);

        TrailFirstPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        TrailFirstPhoto.Attach(WellKnownUsers.Explorer);

        TrailSecondPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        TrailSecondPhoto.Attach(WellKnownUsers.Explorer);

        TrailThirdPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        TrailThirdPhoto.Attach(WellKnownUsers.Explorer);

        SoldTrailFirstPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        SoldTrailFirstPhoto.Attach(WellKnownUsers.Explorer);

        SoldTrailSecondPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        SoldTrailSecondPhoto.Attach(WellKnownUsers.Explorer);

        SoldTrailThirdPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        SoldTrailThirdPhoto.Attach(WellKnownUsers.Explorer);

        VenueTrailFirstPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VenueTrailFirstPhoto.Attach(WellKnownUsers.Explorer);

        VenueTrailSecondPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VenueTrailSecondPhoto.Attach(WellKnownUsers.Explorer);

        VenueTrailThirdPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VenueTrailThirdPhoto.Attach(WellKnownUsers.Explorer);

        SecondExplorersReviewPhoto = new(WellKnownUsers.SecondExplorer, 800, 600, 1000);
        SecondExplorersReviewPhoto.Attach(WellKnownUsers.SecondExplorer);
    }

    public static Image[] All =>
    [
        DraftFirstKeypointPhoto,
        DraftSecondKeypointPhoto,
        LinkedVenueKeypointPhoto,
        RiversideStartPhoto,
        RiversideEndPhoto,
        VineyardsStartPhoto,
        VineyardsEndPhoto,
        MonasteriesStartPhoto,
        MonasteriesEndPhoto,
        LakesideStartPhoto,
        LakesideEndPhoto,
        UnregisteredStartPhoto,
        UnregisteredEndPhoto,
        OrchardsStartPhoto,
        OrchardsEndPhoto,
        IronGateStartPhoto,
        IronGateEndPhoto,
        BelgradeFortressStartPhoto,
        BelgradeFortressEndPhoto,
        TrailFirstPhoto,
        TrailSecondPhoto,
        TrailThirdPhoto,
        SoldTrailFirstPhoto,
        SoldTrailSecondPhoto,
        SoldTrailThirdPhoto,
        VenueTrailFirstPhoto,
        VenueTrailSecondPhoto,
        VenueTrailThirdPhoto,
        SecondExplorersReviewPhoto,
        ExplorersUnattachedImage,
        SecondExplorersUnattachedImage,
        ExpiredUnattachedImage
    ];
}
