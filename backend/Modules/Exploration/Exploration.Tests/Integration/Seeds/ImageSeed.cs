using Exploration.Domain.Images;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class ImageSeed
{
    public static readonly Image DraftFirstKeypointPhoto;
    public static readonly Image DraftSecondKeypointPhoto;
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
    public static readonly Image ExplorersUnattachedImage = new(WellKnownUsers.Explorer, 800, 600, 1000);
    public static readonly Image SecondExplorersUnattachedImage = new(WellKnownUsers.SecondExplorer, 800, 600, 1000);
    public static readonly Image ExpiredUnattachedImage = new(WellKnownUsers.Explorer, 800, 600, 1000, DateTime.UtcNow.AddHours(-30));

    static ImageSeed()
    {
        DraftFirstKeypointPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        DraftFirstKeypointPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        DraftSecondKeypointPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        DraftSecondKeypointPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        RiversideStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        RiversideStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        RiversideEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        RiversideEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        VineyardsStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VineyardsStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        VineyardsEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        VineyardsEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        MonasteriesStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        MonasteriesStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        MonasteriesEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        MonasteriesEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        LakesideStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        LakesideStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        LakesideEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        LakesideEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        UnregisteredStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        UnregisteredStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        UnregisteredEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        UnregisteredEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        OrchardsStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        OrchardsStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        OrchardsEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        OrchardsEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        IronGateStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        IronGateStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        IronGateEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        IronGateEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        BelgradeFortressStartPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        BelgradeFortressStartPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        BelgradeFortressEndPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        BelgradeFortressEndPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        TrailFirstPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        TrailFirstPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        TrailSecondPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        TrailSecondPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        TrailThirdPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        TrailThirdPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        SoldTrailFirstPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        SoldTrailFirstPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        SoldTrailSecondPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        SoldTrailSecondPhoto.AttachToKeypoint(WellKnownUsers.Explorer);

        SoldTrailThirdPhoto = new(WellKnownUsers.Explorer, 800, 600, 1000);
        SoldTrailThirdPhoto.AttachToKeypoint(WellKnownUsers.Explorer);
    }

    public static Image[] All =>
    [
        DraftFirstKeypointPhoto,
        DraftSecondKeypointPhoto,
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
        ExplorersUnattachedImage,
        SecondExplorersUnattachedImage,
        ExpiredUnattachedImage
    ];
}
