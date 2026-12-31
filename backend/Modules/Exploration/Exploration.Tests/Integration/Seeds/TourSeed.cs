using Exploration.Domain.Tours;
using Shared.Tests;

namespace Exploration.Tests.Integration.Seeds;

internal static class TourSeed
{
    public static readonly Tour FortressWalk = new(WellKnownUsers.Explorer, "Šetnja tvrđavom", "Šetnja počinje na Gornjem platou Petrovaradinske tvrđave, vodi pored Sahat kule i podzemnih vojnih galerija, a završava se pogledom na Dunav.", TourDifficulty.Easy, ["istorija", "priroda"], new GroupSize(1, 15));
    public static readonly Tour CityStroll = new(WellKnownUsers.Explorer, "Šetnja centrom", "Kratak opis gradske šetnje.", TourDifficulty.Moderate, ["grad"], new GroupSize(2, 10));
    public static readonly Tour SecondExplorersTrail = new(WellKnownUsers.SecondExplorer, "Tuđa staza", "Kratak opis staze drugog autora.", TourDifficulty.Easy, ["grad"], new GroupSize(1, 8));
    public static readonly Tour PublishableRiverside;
    public static readonly Tour PublishedVineyards;
    public static readonly Tour PublishedMonasteries;
    public static readonly Tour PublishedLakeside;
    public static readonly Tour PublishedUnregistered;
    public static readonly Tour ArchivedOrchards;
    public static readonly Tour PublishedIronGate;
    public static readonly Tour PublishedBelgradeFortress;
    public static readonly Tour DraftWithKeypoints;
    public static readonly Tour DraftWithLinkedVenue;
    public static readonly Tour PublishedThreePointTrail;
    public static readonly Tour PublishedSoldTrail;
    public static readonly Tour PublishedVenueTrail;

    static TourSeed()
    {
        DraftWithKeypoints = new(WellKnownUsers.Explorer, "Nacrt sa tačkama", "Kratak opis nacrta ture sa ključnim tačkama.", TourDifficulty.Easy, ["grad"], new GroupSize(1, 10));
        DraftWithKeypoints.AddKeypoint("Prva tačka", "Opis prve tačke.", ImageSeed.DraftFirstKeypointPhoto.Id, null, false, new Coordinate(45.2517, 19.8369));
        DraftWithKeypoints.AddKeypoint("Druga tačka", "Opis druge tačke.", ImageSeed.DraftSecondKeypointPhoto.Id, "Tajna druge tačke", true, new Coordinate(45.2671, 19.8335));
        DraftWithKeypoints.SetLength(4.1);

        // Unlinking never asks Hospitality, so the venue id need not belong to a demo venue.
        DraftWithLinkedVenue = new(WellKnownUsers.Explorer, "Nacrt sa lokalom", "Kratak opis nacrta ture čija je tačka povezana sa lokalom.", TourDifficulty.Easy, ["hrana"], new GroupSize(1, 10));
        DraftWithLinkedVenue.AddKeypoint("Ručak", "Tačka u lokalu.", ImageSeed.LinkedVenueKeypointPhoto.Id, null, false, new Coordinate(44.8176, 20.4645));
        DraftWithLinkedVenue.LinkKeypointToVenue(DraftWithLinkedVenue.Keypoints[0].Id, Guid.Parse("90000000-0000-0000-0000-000000000001"), true);

        PublishableRiverside = new(WellKnownUsers.Explorer, "Staza uz Dunav", "Staza kreće od Ribarskog ostrva, prati obalu Dunava pored gradske plaže Štrand i završava se kod Mosta slobode, uz više mesta za predah.", TourDifficulty.Easy, ["priroda"], new GroupSize(1, 12));
        PublishableRiverside.AddKeypoint("Početak staze", "Polazna tačka ture.", ImageSeed.RiversideStartPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishableRiverside.AddKeypoint("Kraj staze", "Završna tačka ture.", ImageSeed.RiversideEndPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishableRiverside.SetTransportTimes([new TransportTime(TransportMode.Walking, [5400])]);
        PublishableRiverside.SetLength(3.2);

        PublishedVineyards = new(WellKnownUsers.Explorer, "Vinogradi Sremskih Karlovaca", "Tura vodi kroz vinograde na obroncima Fruške gore, uz obilazak dva porodična podruma i degustaciju bermeta u Sremskim Karlovcima.", TourDifficulty.Moderate, ["vino", "priroda"], new GroupSize(2, 20));
        PublishedVineyards.AddKeypoint("Početak staze", "Polazna tačka ture.", ImageSeed.VineyardsStartPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishedVineyards.AddKeypoint("Kraj staze", "Završna tačka ture.", ImageSeed.VineyardsEndPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishedVineyards.SetTransportTimes([new TransportTime(TransportMode.Bicycle, [3600])]);
        PublishedVineyards.SetLength(3.2);
        PublishedVineyards.Publish(0);

        PublishedMonasteries = new(WellKnownUsers.Explorer, "Fruškogorski manastiri", "Tura obilazi tri fruškogorska manastira: Krušedol, Grgeteg i Novo Hopovo, sa pauzom za ručak u podnožju nacionalnog parka.", TourDifficulty.Hard, ["istorija"], new GroupSize(4, 16));
        PublishedMonasteries.AddKeypoint("Početak staze", "Polazna tačka ture.", ImageSeed.MonasteriesStartPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishedMonasteries.AddKeypoint("Kraj staze", "Završna tačka ture.", ImageSeed.MonasteriesEndPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishedMonasteries.SetLegStory(PublishedMonasteries.Keypoints[0].Id, "Put ka manastirima prati stari trag putnika.");
        PublishedMonasteries.SetTransportTimes([new TransportTime(TransportMode.Car, [2700])]);
        PublishedMonasteries.SetLength(3.2);
        PublishedMonasteries.Publish(0);

        PublishedLakeside = new(WellKnownUsers.Explorer, "Šetnja oko Ludaškog jezera", "Laka šetnja po stazi oko Ludaškog jezera, sa tornjevima za posmatranje ptica, drvenim mostićima i klupama za odmor tokom cele staze.", TourDifficulty.Easy, ["priroda"], new GroupSize(4, 16));
        PublishedLakeside.AddKeypoint("Početak staze", "Polazna tačka ture.", ImageSeed.LakesideStartPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishedLakeside.AddKeypoint("Kraj staze", "Završna tačka ture.", ImageSeed.LakesideEndPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishedLakeside.SetTransportTimes([new TransportTime(TransportMode.Walking, [7200])]);
        PublishedLakeside.SetLength(3.2);
        PublishedLakeside.Publish(0);

        PublishedUnregistered = new(WellKnownUsers.Explorer, "Tura bez ponude", "Tura koja je objavljena, ali nije registrovana u Payment-u, pa se ne prikazuje u spisku sve dok Payment ne dobije njen proizvod.", TourDifficulty.Moderate, ["tišina"], new GroupSize(1, 10));
        PublishedUnregistered.AddKeypoint("Početak staze", "Polazna tačka ture.", ImageSeed.UnregisteredStartPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishedUnregistered.AddKeypoint("Kraj staze", "Završna tačka ture.", ImageSeed.UnregisteredEndPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishedUnregistered.SetTransportTimes([new TransportTime(TransportMode.Walking, [1800])]);
        PublishedUnregistered.SetLength(1.5);
        PublishedUnregistered.Publish(0);

        ArchivedOrchards = new(WellKnownUsers.Explorer, "Voćnjaci Fruške gore", "Tura vodi kroz voćnjake na južnim padinama Fruške gore, uz zaustavljanje kod seoskih domaćinstava i degustaciju domaćih sokova i rakija.", TourDifficulty.Moderate, ["priroda"], new GroupSize(4, 16));
        ArchivedOrchards.AddKeypoint("Početak staze", "Polazna tačka ture.", ImageSeed.OrchardsStartPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        ArchivedOrchards.AddKeypoint("Kraj staze", "Završna tačka ture.", ImageSeed.OrchardsEndPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        ArchivedOrchards.SetTransportTimes([new TransportTime(TransportMode.Bicycle, [4500])]);
        ArchivedOrchards.SetLength(3.2);
        ArchivedOrchards.Publish(0);
        ArchivedOrchards.Archive();

        PublishedIronGate = new(WellKnownUsers.Explorer, "Đerdapska klisura", "Vožnja kroz najdužu probojnicu Dunava u Evropi, sa pauzama na vidikovcima iznad reke, a tura se završava povratkom do Kalemegdana.", TourDifficulty.Moderate, ["priroda"], new GroupSize(2, 12));
        PublishedIronGate.AddKeypoint("Lepenski vir", "Arheološko nalazište na obali Dunava.", ImageSeed.IronGateStartPhoto.Id, "Najstarije naselje je ispod današnjeg nivoa reke.", true, new Coordinate(44.5571, 22.0271));
        PublishedIronGate.AddKeypoint("Golubački grad", "Srednjovekovna tvrđava na ulazu u klisuru.", ImageSeed.IronGateEndPhoto.Id, "Jedna kula tvrđave stoji u samom Dunavu.", false, new Coordinate(44.6625, 21.6814));
        PublishedIronGate.SetTransportTimes([new TransportTime(TransportMode.Car, [14400])]);
        PublishedIronGate.SetLength(110);
        PublishedIronGate.Publish(0);

        PublishedBelgradeFortress = new(WellKnownUsers.Explorer, "Kalemegdan", "Šetnja Beogradskom tvrđavom od Stambol kapije do Pobednika, sa pogledom na ušće Save u Dunav i obilaskom Rimskog bunara.", TourDifficulty.Easy, ["istorija"], new GroupSize(1, 20));
        PublishedBelgradeFortress.AddKeypoint("Stambol kapija", "Ulaz u tvrđavu.", ImageSeed.BelgradeFortressStartPhoto.Id, null, true, new Coordinate(44.8205, 20.4527));
        PublishedBelgradeFortress.AddKeypoint("Pobednik", "Spomenik iznad ušća.", ImageSeed.BelgradeFortressEndPhoto.Id, null, true, new Coordinate(44.8233, 20.4497));
        PublishedBelgradeFortress.SetLegStory(PublishedBelgradeFortress.Keypoints[1].Id, "Staza ka Pobedniku vodi preko starog bedema.");
        PublishedBelgradeFortress.AddStorypoint(PublishedBelgradeFortress.Keypoints[0].Id, StorypointKind.AtKeypoint, "Stari fenjer", "Fenjer je nekada goreo celu zimu.", new Coordinate(44.8206, 20.4528), 50);
        PublishedBelgradeFortress.SetTransportTimes([new TransportTime(TransportMode.Walking, [5400])]);
        PublishedBelgradeFortress.SetLength(2.5);
        PublishedBelgradeFortress.Publish(0);

        PublishedThreePointTrail = new(WellKnownUsers.Explorer, "Staza sa tri tačke", "Staza sa tri ključne tačke kroz stari deo grada, sa pauzama na trgu, kod česme i na vidikovcu iznad reke, pogodna za sve uzraste.", TourDifficulty.Easy, ["priroda"], new GroupSize(1, 10));
        PublishedThreePointTrail.AddKeypoint("Trg", "Prva tačka na trgu.", ImageSeed.TrailFirstPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishedThreePointTrail.AddKeypoint("Česma", "Druga tačka kod česme.", ImageSeed.TrailSecondPhoto.Id, null, false, new Coordinate(45.2600, 19.8350));
        PublishedThreePointTrail.AddKeypoint("Vidikovac", "Treća tačka na vidikovcu.", ImageSeed.TrailThirdPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishedThreePointTrail.SetLegStory(PublishedThreePointTrail.Keypoints[1].Id, "Ulica od trga prati staro korito potoka.");
        PublishedThreePointTrail.AddStorypoint(PublishedThreePointTrail.Keypoints[1].Id, StorypointKind.AtKeypoint, "Stara lipa", "Pod ovom lipom su se nekada sklapali poslovi.", new Coordinate(45.2602, 19.8353), 50);
        PublishedThreePointTrail.AddStorypoint(PublishedThreePointTrail.Keypoints[2].Id, StorypointKind.OnTheWay, "Kovačnica", "Ovde je radila poslednja kovačnica u gradu.", new Coordinate(45.2640, 19.8341), 80);
        PublishedThreePointTrail.SetLegStory(PublishedThreePointTrail.Keypoints[2].Id, "Uspon ka vidikovcu vodi kroz borovu dolinu.");
        PublishedThreePointTrail.AddStorypoint(PublishedThreePointTrail.Keypoints[0].Id, StorypointKind.AtKeypoint, "Stari sat", "Sat na trgu kasni od jedne davne poplave.", new Coordinate(45.2518, 19.8370), 50);
        PublishedThreePointTrail.AddStorypoint(PublishedThreePointTrail.Keypoints[1].Id, StorypointKind.OnTheWay, "Mali most", "Most su zidari sagradili bez ijednog eksera.", new Coordinate(45.2560, 19.8360), 60);
        PublishedThreePointTrail.SetTransportTimes([new TransportTime(TransportMode.Walking, [1800, 1800])]);
        PublishedThreePointTrail.SetLength(2.0);
        PublishedThreePointTrail.Publish(0);

        PublishedSoldTrail = new(WellKnownUsers.Explorer, "Prodata staza", "Staza sa tri ključne tačke kroz stari deo grada koju je već kupio jedan putnik, sa pauzama na trgu, kod česme i na vidikovcu iznad reke.", TourDifficulty.Easy, ["priroda"], new GroupSize(1, 10));
        PublishedSoldTrail.AddKeypoint("Trg", "Prva tačka na trgu.", ImageSeed.SoldTrailFirstPhoto.Id, null, true, new Coordinate(45.2517, 19.8369));
        PublishedSoldTrail.AddKeypoint("Česma", "Druga tačka kod česme.", ImageSeed.SoldTrailSecondPhoto.Id, "Tajna česme", false, new Coordinate(45.2600, 19.8350));
        PublishedSoldTrail.AddKeypoint("Vidikovac", "Treća tačka na vidikovcu.", ImageSeed.SoldTrailThirdPhoto.Id, null, false, new Coordinate(45.2671, 19.8335));
        PublishedSoldTrail.SetLegStory(PublishedSoldTrail.Keypoints[1].Id, "Ovuda su trgovci nekada nosili vodu do trga.");
        PublishedSoldTrail.AddStorypoint(PublishedSoldTrail.Keypoints[1].Id, StorypointKind.OnTheWay, "Pekara na uglu", "Miris hleba je budio celu ulicu pre zore.", new Coordinate(45.2560, 19.8360), 60);
        PublishedSoldTrail.AddStorypoint(PublishedSoldTrail.Keypoints[1].Id, StorypointKind.AtKeypoint, "Kameni lav", "Lav je donet iz starog dvorca.", new Coordinate(45.2601, 19.8352), 50);
        PublishedSoldTrail.SetLegStory(PublishedSoldTrail.Keypoints[0].Id, "Do trga se nekada dolazilo kroz gradsku kapiju.");
        PublishedSoldTrail.SetLegStory(PublishedSoldTrail.Keypoints[2].Id, "Uspon ka vidikovcu prolazi pored starog mlina.");
        PublishedSoldTrail.AddStorypoint(PublishedSoldTrail.Keypoints[0].Id, StorypointKind.AtKeypoint, "Stari bunar", "Bunar je dugo bio jedina voda u kraju.", new Coordinate(45.2517, 19.8385), 50);
        PublishedSoldTrail.AddStorypoint(PublishedSoldTrail.Keypoints[0].Id, StorypointKind.AtKeypoint, "Plava kapija", "Kapiju je ofarbao brodar po povratku sa reke.", new Coordinate(45.2518, 19.8370), 50);
        PublishedSoldTrail.AddStorypoint(PublishedSoldTrail.Keypoints[0].Id, StorypointKind.OnTheWay, "Uska ulica", "Kroz ulicu su prolazila samo mala kola.", new Coordinate(45.2500, 19.8345), 50);
        PublishedSoldTrail.SetTransportTimes([new TransportTime(TransportMode.Walking, [1800, 1800])]);
        PublishedSoldTrail.SetLength(2.0);
        PublishedSoldTrail.Publish(0);

        // Ten minutes of walking between the keypoints, each at a venue of VenueSeed. Konak Sirmijum
        // has no premium any more, as when its owner's premium ends after the link was made.
        PublishedVenueTrail = new(WellKnownUsers.Explorer, "Gastro staza", "Staza od restorana u Skadarliji preko kafeterije na trgu do konaka, sa zakazanim ulaskom u svaki lokal na putu i kratkim predahom.", TourDifficulty.Easy, ["hrana"], new GroupSize(1, 10));
        PublishedVenueTrail.AddKeypoint("Restoran", "Prva tačka u restoranu.", ImageSeed.VenueTrailFirstPhoto.Id, null, true, new Coordinate(44.8176, 20.4645));
        PublishedVenueTrail.AddKeypoint("Kafeterija", "Druga tačka u kafeteriji.", ImageSeed.VenueTrailSecondPhoto.Id, null, false, new Coordinate(44.8190, 20.4630));
        PublishedVenueTrail.AddKeypoint("Konak", "Treća tačka u konaku.", ImageSeed.VenueTrailThirdPhoto.Id, null, false, new Coordinate(44.8200, 20.4610));
        PublishedVenueTrail.LinkKeypointToVenue(PublishedVenueTrail.Keypoints[0].Id, VenueSeed.SkadarskaKucaForFour.Id, true);
        PublishedVenueTrail.LinkKeypointToVenue(PublishedVenueTrail.Keypoints[1].Id, VenueSeed.KafeterijaTrgForFour.Id, true);
        PublishedVenueTrail.LinkKeypointToVenue(PublishedVenueTrail.Keypoints[2].Id, VenueSeed.KonakSirmijumForTen.Id, true);
        PublishedVenueTrail.SetTransportTimes([new TransportTime(TransportMode.Walking, [600, 600])]);
        PublishedVenueTrail.SetLength(1.0);
        PublishedVenueTrail.Publish(0);
    }

    public static Tour[] All => [FortressWalk, CityStroll, SecondExplorersTrail, PublishableRiverside, PublishedVineyards, PublishedMonasteries, PublishedLakeside, PublishedUnregistered, ArchivedOrchards, DraftWithKeypoints, DraftWithLinkedVenue, PublishedIronGate, PublishedBelgradeFortress, PublishedThreePointTrail, PublishedSoldTrail, PublishedVenueTrail];
}
