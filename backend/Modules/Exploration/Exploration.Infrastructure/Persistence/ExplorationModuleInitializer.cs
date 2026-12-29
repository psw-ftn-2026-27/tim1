using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Images;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Payment.Contracts;

namespace Exploration.Infrastructure.Persistence;

internal sealed class ExplorationModuleInitializer : IHostedService
{
    private static readonly Guid FirstExplorer = Guid.Parse("20000000-0000-0000-0000-000000000001");
    private static readonly Guid SecondExplorer = Guid.Parse("20000000-0000-0000-0000-000000000002");

    private readonly IServiceProvider _serviceProvider;
    private readonly IHostEnvironment _environment;
    private readonly IHostApplicationLifetime _lifetime;

    public ExplorationModuleInitializer(IServiceProvider serviceProvider, IHostEnvironment environment, IHostApplicationLifetime lifetime)
    {
        _serviceProvider = serviceProvider;
        _environment = environment;
        _lifetime = lifetime;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ExplorationDbContext>();
        await dbContext.Database.MigrateAsync();

        if (_environment.IsDevelopment() && !await dbContext.Tours.AnyAsync())
        {
            var images = new List<Image>();
            var offers = new List<(Tour Tour, decimal Price)>();
            var tours = CreateDemoTours(images, offers);
            dbContext.Tours.AddRange(tours);
            dbContext.Images.AddRange(images);
            dbContext.AvailabilitySchedules.Add(CreateDemoSchedule(tours.Single(tour => tour.Name == "Tajne starog jezgra")));
            await dbContext.SaveChangesAsync();

            // Payment is registered after Exploration, so its schema does not exist yet while this
            // initializer runs. ApplicationStarted fires once every module's initializer has finished.
            _lifetime.ApplicationStarted.Register(() => RegisterDemoOffers(offers));
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // The same call TourAuthoringService makes when an author publishes a tour.
    private void RegisterDemoOffers(List<(Tour Tour, decimal Price)> offers)
    {
        using var scope = _serviceProvider.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        foreach (var (tour, price) in offers)
        {
            paymentApi.RegisterProductAsync(new ProductRegistrationDto(ProductType.Tour, tour.Id, tour.Name, price, tour.AuthorId))
                .GetAwaiter().GetResult();
        }
    }

    // The demo keypoints get image records only, without files; reading their images returns 404.
    private static Guid CreateAttachedImage(List<Image> images)
    {
        var image = new Image(FirstExplorer, 800, 600, 1000);
        image.Attach(FirstExplorer);
        images.Add(image);
        return image.Id;
    }

    // The cathedral has opening hours and a stay; the other keypoints of the tour are always open.
    private static AvailabilitySchedule CreateDemoSchedule(Tour oldTown)
    {
        var schedule = new AvailabilitySchedule(oldTown.Id);
        var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
        schedule.SetKeypointAvailability(oldTown, oldTown.Keypoints[0].Id, false, 20,
            [.. weekdays.Select(day => new OpeningInterval(day, new TimeOnly(8, 0), new TimeOnly(18, 0))),
             new OpeningInterval(DayOfWeek.Sunday, new TimeOnly(9, 0), new TimeOnly(12, 0))],
            [new AvailabilityException(new DateOnly(2027, 1, 7), null, null)]);
        schedule.SetKeypointAvailability(oldTown, oldTown.Keypoints[1].Id, true, 10, [], []);
        return schedule;
    }

    private static List<Tour> CreateDemoTours(List<Image> images, List<(Tour Tour, decimal Price)> offers)
    {
        var fortress = new Tour(FirstExplorer, "Šetnja Petrovaradinskom tvrđavom",
            "Šetnja počinje na Gornjem platou Petrovaradinske tvrđave, vodi pored Sahat kule i podzemnih vojnih galerija, a završava se pogledom na Dunav i stari deo Novog Sada.",
            TourDifficulty.Easy, ["istorija", "priroda"], new GroupSize(1, 15));
        fortress.AddKeypoint("Gornji plato", "Polazna tačka na Gornjem platou tvrđave.", CreateAttachedImage(images), null, true, new Coordinate(45.2517, 19.8647));
        fortress.AddKeypoint("Vidikovac na Dunav", "Završna tačka sa pogledom na Dunav i stari deo grada.", CreateAttachedImage(images), null, false, new Coordinate(45.2530, 19.8610));
        fortress.SetTransportTimes([new TransportTime(TransportMode.Walking, [7200])]);
        fortress.SetLength(2.7);
        fortress.Publish(0);
        offers.Add((fortress, 0));

        var fruskaGora = new Tour(FirstExplorer, "Biciklom preko Fruške gore",
            "Ruta vodi od Sremske Kamenice preko Popovice do Iriškog venca, pored manastira Beočin i vidikovaca sa kojih se vidi ceo Srem, uz nekoliko dužih uspona.",
            TourDifficulty.Hard, ["biciklizam", "planina"], new GroupSize(2, 8));
        fruskaGora.AddKeypoint("Sremska Kamenica", "Polazna tačka rute u podnožju Fruške gore.", CreateAttachedImage(images), null, true, new Coordinate(45.2290, 19.8640));
        fruskaGora.AddKeypoint("Iriški venac", "Završna tačka rute na grebenu Fruške gore.", CreateAttachedImage(images), null, false, new Coordinate(45.1560, 19.7220));
        fruskaGora.SetTransportTimes([new TransportTime(TransportMode.Bicycle, [14400])]);
        fruskaGora.SetLength(18.4);
        fruskaGora.Publish(1200);
        offers.Add((fruskaGora, 1200));

        var cityCenter = new Tour(FirstExplorer, "Obilazak centra grada",
            "Kratak obilazak Trga slobode, Dunavske ulice i Dunavskog parka.",
            TourDifficulty.Moderate, ["grad"], new GroupSize(1, 20));

        var vineyards = new Tour(FirstExplorer, "Degustacija u sremskim vinogradima",
            "Tura vodi kroz vinograde Sremskih Karlovaca, uz zaustavljanje u podrumima i degustaciju lokalnih vina, a završava se na vidikovcu iznad Dunava.",
            TourDifficulty.Moderate, ["gastronomija", "priroda"], new GroupSize(2, 8));
        vineyards.AddKeypoint("Podrum u Sremskim Karlovcima", "Polazna tačka sa degustacijom prvog vina.", CreateAttachedImage(images), null, true, new Coordinate(45.2000, 20.0960));
        vineyards.AddKeypoint("Vidikovac iznad Dunava", "Završna tačka sa pogledom na reku.", CreateAttachedImage(images), null, false, new Coordinate(45.2050, 20.1000));
        vineyards.SetTransportTimes([new TransportTime(TransportMode.Car, [5400])]);
        vineyards.SetLength(4.9);
        vineyards.Publish(0);
        vineyards.Archive();

        var oldTown = new Tour(SecondExplorer, "Tajne starog jezgra",
            "Šetnja kroz staro jezgro grada, od Katedrale do keja, sa pričama koje se ne nalaze u vodičima. Samo prva i poslednja tačka su otvorene za sve.",
            TourDifficulty.Easy, ["istorija", "grad"], new GroupSize(1, 12));
        oldTown.AddKeypoint("Katedrala", "Polazna tačka ispred katedrale.", CreateAttachedImage(images), "Ispod zvonika je sakriven stari pečat grada.", true, new Coordinate(45.2552, 19.8451));
        oldTown.AddKeypoint("Skriveno dvorište", "Mirno dvorište zatvoreno od ulice.", CreateAttachedImage(images), "Treća cigla sa leve strane kapije se pomera.", false, new Coordinate(45.2559, 19.8437));
        oldTown.AddKeypoint("Kej na Dunavu", "Završna tačka na keju uz reku.", CreateAttachedImage(images), "Na klupi pod trećom lipom je urezan datum osnivanja.", true, new Coordinate(45.2571, 19.8419));
        oldTown.SetTransportTimes([new TransportTime(TransportMode.Walking, [2250, 2250])]);
        oldTown.SetLength(1.8);
        oldTown.Publish(600);
        offers.Add((oldTown, 600));

        return [fortress, fruskaGora, cityCenter, vineyards, oldTown];
    }
}
