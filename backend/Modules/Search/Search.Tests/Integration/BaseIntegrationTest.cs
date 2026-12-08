using System.Text.Json;
using Exploration.Infrastructure.Persistence;
using Exploration.Tests.Integration.Seeds;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Search.Tests.Integration;

public sealed class SearchApiFactory : ExplorerApiFactory;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<SearchApiFactory>;

/// <summary>
/// Search owns no data: its tests seed the modules it searches, with those modules' own
/// seeds (each module's InternalsVisibleTo lets this project use them).
/// </summary>
[Collection("Integration")]
public abstract class BaseIntegrationTest
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected readonly SearchApiFactory Factory;

    protected BaseIntegrationTest(SearchApiFactory factory)
    {
        Factory = factory;
        Factory.Reseed<ExplorationDbContext>(ExplorationSeed.All);
        Factory.Reseed<GamesDbContext>(GamesSeed.All);
        Factory.Reseed<SocialDbContext>(SocialSeed.All);
    }
}
