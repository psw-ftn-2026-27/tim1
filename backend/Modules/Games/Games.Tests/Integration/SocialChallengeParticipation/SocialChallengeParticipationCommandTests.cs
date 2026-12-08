using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Domain.ChallengeCompletions;
using Games.Domain.SocialChallengeExecutions;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SocialChallengeParticipation;

public sealed class SocialChallengeParticipationCommandTests : BaseIntegrationTest
{
    private const string ChallengesUrl = "/api/games/play/social-challenges";

    public SocialChallengeParticipationCommandTests(GamesApiFactory factory)
        : base(factory, SocialChallengeParticipationSeed.All) { }

    [Fact]
    public async Task aktivacija_nepostojeceg_izazova_vraca_not_found()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.PostAsync($"{ChallengesUrl}/{Guid.NewGuid()}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task provera_prisustva_neclana_vraca_not_found()
    {
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var execution = SocialChallengeExecutionSeed.StaleAttendance;

        var response = await client.PostAsync(
            $"{ChallengesUrl}/{execution.ChallengeId}/executions/{execution.Id}/presence", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task administrator_ne_moze_da_aktivira_izazov()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        var challenge = SocialChallengeSeed.ParticipationConcurrent;

        var response = await client.PostAsync($"{ChallengesUrl}/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task pozicija_postavljena_u_games_dostupna_je_kroz_i21()
    {
        using var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
        var position = new { Latitude = 45.25505, Longitude = 19.84515 };

        var response = await client.PutAsJsonAsync($"{ChallengesUrl}/position", position);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await client.GetFromJsonAsync<Exploration.Contracts.UserPositionDto>(
            "/api/exploration/user-positions/mine");
        saved.Should().NotBeNull();
        saved!.Latitude.Should().Be(position.Latitude);
        saved.Longitude.Should().Be(position.Longitude);
    }

    [Fact]
    public async Task podoban_igrac_aktivira_izazov_uz_sacuvanu_poziciju()
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");
        var challenge = SocialChallengeSeed.ParticipationConcurrent;
        await SavePositionAsync(client, challenge.Latitude, challenge.Longitude);

        var response = await client.PostAsync($"{ChallengesUrl}/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.ChallengeId == challenge.Id);
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
        execution.Participants.Should().ContainSingle().Which.PlayerId.Should().Be(playerId);
        execution.Participants.Single().PresenceConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task igrac_van_opsega_ne_aktivira_izazov()
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");
        var challenge = SocialChallengeSeed.ParticipationConcurrent;
        await SavePositionAsync(client, 0, 0);

        var response = await client.PostAsync($"{ChallengesUrl}/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.SocialChallengeExecutions.Any(execution => execution.ChallengeId == challenge.Id).Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task nedostupan_ili_resen_izazov_ne_prihvata_aktivaciju(bool alreadySolved)
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var challenge = alreadySolved ? SocialChallengeSeed.ParticipationOpen : SocialChallengeSeed.DraftQuayWalk;
        using var before = Factory.CreateContext<GamesDbContext>();
        var executionsBefore = before.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challenge.Id).Select(execution => execution.Id).ToList();

        var response = await client.PostAsync($"{ChallengesUrl}/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var after = Factory.CreateContext<GamesDbContext>();
        after.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challenge.Id).Select(execution => execution.Id)
            .Should().BeEquivalentTo(executionsBefore);
    }

    [Fact]
    public async Task istovremene_aktivacije_dele_jednu_izvedbu_i_ne_dupliraju_clanstvo()
    {
        var firstPlayer = Guid.NewGuid();
        var secondPlayer = Guid.NewGuid();
        using var firstClient = Factory.CreateClientFor(firstPlayer, "explorer");
        using var secondClient = Factory.CreateClientFor(secondPlayer, "explorer");
        var challenge = SocialChallengeSeed.ParticipationConcurrent;
        await SavePositionAsync(firstClient, challenge.Latitude, challenge.Longitude);
        await SavePositionAsync(secondClient, challenge.Latitude, challenge.Longitude);
        var url = $"{ChallengesUrl}/{challenge.Id}/activate";

        var responses = await Task.WhenAll(
            firstClient.PostAsync(url, null), secondClient.PostAsync(url, null), firstClient.PostAsync(url, null));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.ChallengeId == challenge.Id);
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
        execution.PresentPlayerIds(DateTime.UtcNow).Should().BeEquivalentTo(new[] { firstPlayer, secondPlayer });
    }

    [Fact]
    public async Task nedostupna_pozicija_ne_produzava_potvrdu_prisustva()
    {
        var seeded = SocialChallengeExecutionSeed.StaleAttendance;
        using var client = Factory.CreateClientFor(SocialChallengeExecutionSeed.PlayerWithoutPosition, "explorer");

        var response = await client.PostAsync(PresenceUrl(seeded), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.Id == seeded.Id);
        execution.Participants.Should().ContainSingle().Which.PresenceConfirmedAt.Should().BeNull();
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
    }

    [Fact]
    public async Task provera_nepromenjene_pozicije_obnavlja_prisustvo()
    {
        var seeded = SocialChallengeExecutionSeed.WaitingForBothPlayers;
        var challenge = SocialChallengeSeed.ParticipationThreshold;
        using var client = Factory.CreateClientFor(SocialChallengeExecutionSeed.FirstCheckingPlayer, "explorer");
        await SavePositionAsync(client, challenge.Latitude, challenge.Longitude);

        var response = await client.PostAsync(PresenceUrl(seeded), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.Id == seeded.Id);
        execution.PresentPlayerIds(DateTime.UtcNow).Should().Equal(SocialChallengeExecutionSeed.FirstCheckingPlayer);
    }

    [Fact]
    public async Task izlazak_iz_opsega_ponistava_prethodnu_potvrdu()
    {
        var seeded = SocialChallengeExecutionSeed.WaitingForBothPlayers;
        var playerId = SocialChallengeExecutionSeed.FirstCheckingPlayer;
        using var client = Factory.CreateClientFor(playerId, "explorer");
        await SavePositionAsync(client, 0, 0);

        var response = await client.PostAsync(PresenceUrl(seeded), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.Id == seeded.Id);
        execution.Participants.Single(participant => participant.PlayerId == playerId)
            .PresenceConfirmedAt.Should().BeNull();
        execution.PresentPlayerIds(DateTime.UtcNow).Should().BeEmpty();
    }

    [Fact]
    public async Task paralelne_provere_resavaju_izazov_i_upisuju_jedan_rezultat_po_igracu()
    {
        var firstPlayer = SocialChallengeExecutionSeed.FirstCheckingPlayer;
        var secondPlayer = SocialChallengeExecutionSeed.SecondCheckingPlayer;
        using var firstClient = Factory.CreateClientFor(firstPlayer, "explorer");
        using var secondClient = Factory.CreateClientFor(secondPlayer, "explorer");
        var challenge = SocialChallengeSeed.ParticipationThreshold;
        await SavePositionAsync(firstClient, challenge.Latitude, challenge.Longitude);
        await SavePositionAsync(secondClient, challenge.Latitude, challenge.Longitude);
        var seeded = SocialChallengeExecutionSeed.WaitingForBothPlayers;
        var url = PresenceUrl(seeded);

        var responses = await Task.WhenAll(
            firstClient.PostAsync(url, null), secondClient.PostAsync(url, null),
            secondClient.PostAsync(url, null), firstClient.PostAsync(url, null));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.ChallengeId == challenge.Id);
        var results = context.ChallengeCompletions.Where(result => result.ChallengeId == challenge.Id).ToList();
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Completed);
        execution.EndedAt.Should().NotBeNull();
        results.Select(result => result.PlayerId).Should().BeEquivalentTo(new[] { firstPlayer, secondPlayer });
        results.Should().OnlyContain(result => result.ChallengeType == ChallengeType.Social
            && result.CompletedAt == execution.EndedAt && result.ExperiencePointsAwarded == challenge.ExperiencePoints);
    }

    [Fact]
    public async Task provera_povucenog_izazova_zatvara_izvedbu_bez_novog_rezultata()
    {
        var seeded = SocialChallengeExecutionSeed.RetiredChallenge;
        using var client = Factory.CreateClientFor(SocialChallengeExecutionSeed.PlayerWithoutPosition, "explorer");
        using var before = Factory.CreateContext<GamesDbContext>();
        var count = before.ChallengeCompletions.Count(result => result.ChallengeId == seeded.ChallengeId);

        var response = await client.PostAsync(PresenceUrl(seeded), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var after = Factory.CreateContext<GamesDbContext>();
        var execution = after.SocialChallengeExecutions.Single(execution => execution.Id == seeded.Id);
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Expired);
        after.ChallengeCompletions.Count(result => result.ChallengeId == seeded.ChallengeId).Should().Be(count);
    }

    [Fact]
    public async Task aktivacija_u_novom_prozoru_zatvara_prethodnu_izvedbu_i_otvara_novu()
    {
        var playerId = Guid.NewGuid();
        using var client = Factory.CreateClientFor(playerId, "explorer");
        var challenge = SocialChallengeSeed.ParticipationRollover;
        var previousWindow = SocialChallengeExecutionSeed.PreviousWindow;
        await SavePositionAsync(client, challenge.Latitude, challenge.Longitude);

        var response = await client.PostAsync($"{ChallengesUrl}/{challenge.Id}/activate", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var executions = context.SocialChallengeExecutions
            .Where(execution => execution.ChallengeId == challenge.Id).ToList();
        executions.Single(execution => execution.Id == previousWindow.Id)
            .Status.Should().Be(SocialChallengeExecutionStatus.Expired);
        var current = executions.Single(execution => execution.Status == SocialChallengeExecutionStatus.Active);
        current.Id.Should().NotBe(previousWindow.Id);
        current.Participants.Should().ContainSingle().Which.PlayerId.Should().Be(playerId);
        context.ChallengeCompletions.Any(result => result.ChallengeId == challenge.Id).Should().BeFalse();
    }

    [Fact]
    public async Task zakasnela_provera_zavrsene_izvedbe_ne_menja_tekucu_izvedbu()
    {
        var previous = SocialChallengeExecutionSeed.ExpiredBeforeStaleAttendance;
        var current = SocialChallengeExecutionSeed.StaleAttendance;
        using var client = Factory.CreateClientFor(SocialChallengeExecutionSeed.PlayerWithoutPosition, "explorer");

        var response = await client.PostAsync(PresenceUrl(previous), null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var execution = context.SocialChallengeExecutions.Single(execution => execution.Id == current.Id);
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
        var actualPresence = execution.Participants.Should().ContainSingle().Which.PresenceConfirmedAt;
        var seededPresence = current.Participants.Single().PresenceConfirmedAt;
        if (seededPresence is DateTime confirmedAt)
        {
            actualPresence.Should().BeCloseTo(confirmedAt, TimeSpan.FromMilliseconds(1));
        }
        else
        {
            actualPresence.Should().BeNull();
        }
    }

    private static string PresenceUrl(SocialChallengeExecution execution)
    {
        return $"{ChallengesUrl}/{execution.ChallengeId}/executions/{execution.Id}/presence";
    }

    private static async Task SavePositionAsync(HttpClient client, double latitude, double longitude)
    {
        using var response = await client.PutAsJsonAsync("/api/exploration/user-positions/mine",
            new { latitude, longitude });
        response.EnsureSuccessStatusCode();
    }
}
