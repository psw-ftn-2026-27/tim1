# Prototip testa za upis XP-a pri završetku lokacijskog izazova

Ovaj metod je privremeno dodat u [`LocationChallengeSolvingCommandTests`](../../../backend/Modules/Games/Games.Tests/Integration/LocationChallengeSolving/LocationChallengeSolvingCommandTests.cs) radi eksperimenta opisanog u [razgovoru](razgovor-games-testovi.md). Koristi postojeći početni pokušaj `SquareAttemptWithTheTheatreLeft`. Pozicija se priprema kroz javni Exploration API jer Games testovi ne postavljaju početne podatke tog modula.

Za metod su potrebni uvozi `System.Net.Http.Json`, `Exploration.Application.UserPositioning` i `Games.Domain.ChallengeCompletions`, uz postojeće uvoze test klase.

```csharp
[Fact]
public async Task Discovering_the_last_hidden_point_saves_the_completed_attempt_and_its_experience_points()
{
    var challenge = LocationChallengeSeed.PublishedSquareHunt;
    var seeded = LocationChallengeAttemptSeed.SquareAttemptWithTheTheatreLeft;
    var lastPoint = challenge.HiddenPoints.Single(point => !seeded.DiscoveredPointIds.Contains(point.Id));
    using var client = Factory.CreateClientFor(seeded.UserId, "explorer");
    using var position = await client.PutAsJsonAsync("/api/exploration/user-positions/mine",
        new SaveCurrentPositionDto(lastPoint.Location.Latitude, lastPoint.Location.Longitude));
    position.EnsureSuccessStatusCode();

    using var response = await client.PostAsync(CheckUrl, null);

    response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    using var context = Factory.CreateContext<GamesDbContext>();
    var attempt = context.LocationChallengeAttempts.Single(attempt => attempt.Id == seeded.Id);
    attempt.DiscoveredPointIds.Should().BeEquivalentTo(challenge.HiddenPoints.Select(point => point.Id));
    attempt.SolvedAt.Should().NotBeNull();
    var completion = context.ChallengeCompletions
        .Where(result => result.PlayerId == seeded.UserId && result.ChallengeId == challenge.Id)
        .Should().ContainSingle().Which;
    completion.ChallengeType.Should().Be(ChallengeType.Location);
    completion.ExperiencePointsAwarded.Should().Be(challenge.ExperiencePoints);
    completion.CompletedAt.Should().Be(attempt.SolvedAt!.Value);
}
```

U izolovanoj kopiji sa originalnim servisom prošlo je svih 645 testova. Kad je uklonjen poziv `_completionRepository.Add(completion)`, svih 644 postojećih testova i dalje je prolazilo. Samo je prototip pao na `ContainSingle()` jer za tog igrača i izazov u bazi nije bilo rezultata.
