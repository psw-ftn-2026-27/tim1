using System.Text.Json;
using System.Text.Json.Serialization;
using Exploration.Infrastructure.Persistence;
using Hospitality.Infrastructure.Persistence;
using Hospitality.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Hospitality.Tests.Integration;

public sealed class HospitalityApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<HospitalityApiFactory>;

[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly HospitalityApiFactory Factory;

    protected BaseIntegrationTest(HospitalityApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<HospitalityDbContext>(HospitalitySeed.All);
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All);
    }
}
