using Identity.Infrastructure;
using Identity.Infrastructure.Cleanup;
using Identity.Tests.Integration.Seeds;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Tests;
using Xunit;

namespace Identity.Tests.Integration;

public sealed class IdentityApiFactory : ExplorerApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        // The daily cleanup would delete seeded accounts at an unknown moment; the tests run the
        // removal themselves.
        builder.ConfigureServices(services => services.Remove(services.Single(service =>
            service.ServiceType == typeof(IHostedService)
            && service.ImplementationType == typeof(UnconfirmedAccountsCleanup))));
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<IdentityApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected readonly IdentityApiFactory Factory;

    protected BaseIntegrationTest(IdentityApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<IdentityModuleDbContext>(IdentitySeed.All);
    }
}
