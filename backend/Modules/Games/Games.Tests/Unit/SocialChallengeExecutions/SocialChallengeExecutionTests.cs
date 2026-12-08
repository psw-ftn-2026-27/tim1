using FluentAssertions;
using Games.Domain.GeoPositions;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Xunit;

namespace Games.Tests.Unit.SocialChallengeExecutions;

public sealed class SocialChallengeExecutionTests
{
    private static readonly DateTime Now = new(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
    private readonly SocialChallengeParticipationRules _rules = new();

    [Fact]
    public void ponovljeno_pridruzivanje_zadrzava_jedno_clanstvo()
    {
        var playerId = Guid.NewGuid();
        var execution = new SocialChallengeExecution(Guid.NewGuid(), Now);
        execution.Join(playerId, Now);

        execution.Join(playerId, Now.AddSeconds(10));

        execution.Participants.Should().ContainSingle()
            .Which.JoinedAt.Should().Be(Now);
    }

    [Theory]
    [InlineData(29, true)]
    [InlineData(30, false)]
    public void potvrda_vazi_samo_pre_isteka_trideset_sekundi(int elapsedSeconds, bool expectedPresent)
    {
        var playerId = Guid.NewGuid();
        var execution = new SocialChallengeExecution(Guid.NewGuid(), Now);
        execution.Join(playerId, Now);
        execution.ConfirmPresence(playerId, Now);

        var presentPlayers = execution.PresentPlayerIds(Now.AddSeconds(elapsedSeconds));

        presentPlayers.Contains(playerId).Should().Be(expectedPresent);
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
    }

    [Theory]
    [InlineData(1.0, 1.0, false)]
    [InlineData(null, null, false)]
    [InlineData(0.0, 0.0, true)]
    public void nova_provera_odredjuje_prisustvo_bez_promene_clanstva(
        double? latitude, double? longitude, bool expectedPresent)
    {
        var challenge = PublishedChallenge();
        var playerId = Guid.NewGuid();
        var execution = new SocialChallengeExecution(challenge.Id, Now);
        execution.Join(playerId, Now);
        execution.ConfirmPresence(playerId, Now);
        var position = latitude.HasValue && longitude.HasValue
            ? new GeoPosition(latitude.Value, longitude.Value)
            : null;

        _rules.CheckPresence(execution, challenge, playerId, position, Now.AddSeconds(10));

        execution.PresentPlayerIds(Now.AddSeconds(10)).Contains(playerId).Should().Be(expectedPresent);
        execution.Participants.Should().ContainSingle();
    }

    [Fact]
    public void povratak_obnavlja_isteklo_prisustvo_u_istoj_izvedbi()
    {
        var challenge = PublishedChallenge();
        var playerId = Guid.NewGuid();
        var execution = new SocialChallengeExecution(challenge.Id, Now);
        execution.Join(playerId, Now);
        execution.ConfirmPresence(playerId, Now);
        var returnedAt = Now.AddSeconds(40);

        _rules.CheckPresence(execution, challenge, playerId, new GeoPosition(0, 0), returnedAt);

        execution.PresentPlayerIds(returnedAt).Should().Equal(playerId);
        execution.Participants.Should().ContainSingle().Which.JoinedAt.Should().Be(Now);
    }

    [Fact]
    public void prag_nagradjuje_samo_prisutne_u_istom_trenutku()
    {
        var challenge = PublishedChallenge();
        var previousPlayer = Guid.NewGuid();
        var firstPlayer = Guid.NewGuid();
        var secondPlayer = Guid.NewGuid();
        var execution = new SocialChallengeExecution(challenge.Id, Now);
        execution.Join(previousPlayer, Now);
        execution.ConfirmPresence(previousPlayer, Now);
        var finishedAt = Now.AddSeconds(30);
        execution.Join(firstPlayer, finishedAt);
        execution.ConfirmPresence(firstPlayer, finishedAt);
        execution.Join(secondPlayer, finishedAt);

        var completions = _rules.CheckPresence(execution, challenge, secondPlayer, new GeoPosition(0, 0), finishedAt);

        execution.Status.Should().Be(SocialChallengeExecutionStatus.Completed);
        execution.EndedAt.Should().Be(finishedAt);
        completions.Select(completion => completion.PlayerId).Should().BeEquivalentTo(new[] { firstPlayer, secondPlayer });
        completions.Should().OnlyContain(completion =>
            completion.CompletedAt == finishedAt && completion.ExperiencePointsAwarded == challenge.ExperiencePoints);
    }

    [Fact]
    public void zavrsena_izvedba_ne_dodeljuje_rezultat_ponovo()
    {
        var challenge = PublishedChallenge();
        var execution = new SocialChallengeExecution(challenge.Id, Now);
        var firstPlayer = Guid.NewGuid();
        var secondPlayer = Guid.NewGuid();
        execution.Join(firstPlayer, Now);
        execution.ConfirmPresence(firstPlayer, Now);
        execution.Join(secondPlayer, Now);
        execution.ConfirmPresence(secondPlayer, Now);
        _rules.Complete(execution, challenge, Now);

        var completions = _rules.Complete(execution, challenge, Now.AddSeconds(1));

        completions.Should().BeEmpty();
        execution.EndedAt.Should().Be(Now);
    }

    [Fact]
    public void istekao_prozor_zatvara_izvedbu_bez_dobitnika()
    {
        var challenge = PublishedChallenge();
        var playerId = Guid.NewGuid();
        var execution = new SocialChallengeExecution(challenge.Id, Now);
        execution.Join(playerId, Now);
        execution.ConfirmPresence(playerId, Now);
        var closedAt = challenge.WindowEndOn(Now);

        var canCheckPresence = _rules.CanCheckPresence(execution, challenge, playerId, closedAt);

        canCheckPresence.Should().BeFalse();
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Expired);
        execution.EndedAt.Should().Be(closedAt);
    }

    private static SocialChallenge PublishedChallenge()
    {
        var challenge = new SocialChallenge("Together", new TimeOnly(11, 0), new TimeOnly(13, 0),
            2, 100, 75, "Success", 0, 0);
        challenge.Publish();
        return challenge;
    }
}
