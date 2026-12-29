using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Domain.Venues;
using Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Hospitality.Infrastructure.Persistence;

internal sealed class HospitalityModuleInitializer : IHostedService
{
    private const string FirstDemoEmail = "skadarska.kuca@explorer.dev";

    private static readonly Guid FirstAdministrator = Guid.Parse("10000000-0000-0000-0000-000000000001");

    private readonly IServiceProvider _serviceProvider;
    private readonly IHostEnvironment _environment;

    public HospitalityModuleInitializer(IServiceProvider serviceProvider, IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider;
        _environment = environment;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<HospitalityDbContext>();
        await dbContext.Database.MigrateAsync();

        // Looks for the first demo application, not for any, so a database in which somebody has
        // already applied gets the demo venues too.
        if (_environment.IsDevelopment()
            && !await dbContext.PartnershipApplications.AnyAsync(application => application.Email == FirstDemoEmail))
        {
            await AddDemoDataAsync(dbContext, scope.ServiceProvider.GetRequiredService<IIdentityApi>());
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // The owners get accounts without a password and no mail. To sign in as one of them, an
    // administrator opens the application and sends the invitation link.
    private static async Task AddDemoDataAsync(HospitalityDbContext dbContext, IIdentityApi identityApi)
    {
        var demoApplications = CreateDemoApplications();
        foreach (var (id, application, _) in demoApplications)
        {
            // A fixed ID, so when these tables are emptied and filled again, Identity finds the
            // account from the first time instead of refusing an address that is taken.
            dbContext.Entry(application).Property(demo => demo.Id).CurrentValue = id;
            application.Accept(FirstAdministrator, DateTime.UtcNow);
            dbContext.PartnershipApplications.Add(application);
            dbContext.Venues.Add(new Venue(application, application.Id));
        }
        await dbContext.SaveChangesAsync();

        foreach (var (_, application, username) in demoApplications)
        {
            await identityApi.CreateVenueAccountAsync(application.Id, username, application.Email);
        }
    }

    // Invented venues the platform already cooperates with.
    private static List<(Guid Id, PartnershipApplication Application, string Username)> CreateDemoApplications()
    {
        return
        [
            (Guid.Parse("30000000-0000-0000-0000-000000000001"),
                new PartnershipApplication("Skadarska kuća", VenueType.Restaurant, "Skadarska bb, Beograd",
                new GeoLocation(44.8176, 20.4645), "Ana Kostić", FirstDemoEmail, "+381 11 000 101",
                "Domaća kuhinja i živa muzika vikendom."), "skadarska_kuca"),
            (Guid.Parse("30000000-0000-0000-0000-000000000002"),
                new PartnershipApplication("Konak Sirmijum", VenueType.Accommodation, "Stari šor 120, Sremska Mitrovica",
                new GeoLocation(44.9715, 19.6120), "Stefan Ilić", "konak.sirmijum@explorer.dev", "+381 22 000 102",
                "Osam soba i ostava za bicikle."), "konak_sirmijum"),
            (Guid.Parse("30000000-0000-0000-0000-000000000003"),
                new PartnershipApplication("Kafeterija Gradski trg", VenueType.Cafe, "Gradski trg bb, Ruma",
                new GeoLocation(45.0081, 19.8222), "Jelena Marić", "kafeterija.trg@explorer.dev", "+381 22 000 103",
                null), "kafeterija_trg")
        ];
    }
}
