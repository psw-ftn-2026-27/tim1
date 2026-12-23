using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.SocialChallengeParticipation;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.SocialChallengeParticipation;

public sealed class SocialChallengeParticipationQueryTests : BaseIntegrationTest
{
    private const string ChallengesUrl = "/api/games/play/social-challenges";

    public SocialChallengeParticipationQueryTests(GamesApiFactory factory)
        : base(factory, SocialChallengeParticipationSeed.All) { }

    [Fact]
    public async Task dostupni_izazovi_zadrzavaju_ukupan_broj_na_drugoj_stranici()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<AvailableSocialChallengeDto>>(
            $"{ChallengesUrl}?page=2&pageSize=1", JsonOptions);

        page!.TotalCount.Should().Be(3);
        page.Items.Should().ContainSingle().Which.ChallengeId.Should().Be(SocialChallengeSeed.ParticipationConcurrent.Id);
    }

    [Fact]
    public async Task igrac_na_listi_vidi_dostupne_objavljene_izazove()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var page = await client.GetFromJsonAsync<PageResult<AvailableSocialChallengeDto>>(ChallengesUrl, JsonOptions);

        page!.Items.Select(challenge => challenge.ChallengeId)
            .Should().Contain(SocialChallengeSeed.ParticipationConcurrent.Id)
            .And.Contain(SocialChallengeSeed.ParticipationThreshold.Id)
            .And.NotContain(SocialChallengeSeed.ParticipationOpen.Id)
            .And.NotContain(SocialChallengeSeed.RetiredParkRun.Id)
            .And.NotContain(SocialChallengeSeed.DraftQuayWalk.Id);
    }

    [Fact]
    public async Task povratak_prikazuje_izvedbu_bez_zastarelog_prisustva()
    {
        using var client = Factory.CreateClientFor(SocialChallengeExecutionSeed.PlayerWithoutPosition, "explorer");
        var execution = SocialChallengeExecutionSeed.StaleAttendance;

        var participation = await client.GetFromJsonAsync<SocialChallengeParticipationDto>(
            $"{ChallengesUrl}/{execution.ChallengeId}", JsonOptions);

        participation!.Status.Should().Be(SocialChallengeParticipationStatus.Participating);
        participation.ExecutionId.Should().Be(execution.Id);
        participation.ActiveParticipants.Should().Be(0);
        participation.IsPresent.Should().BeFalse();
    }

    [Fact]
    public async Task licni_rezultat_ostaje_vidljiv_posle_povlacenja_izazova()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var completion = ChallengeCompletionSeed.ExplorerSolvedSocialChallenge;

        var participation = await client.GetFromJsonAsync<SocialChallengeParticipationDto>(
            $"{ChallengesUrl}/{completion.ChallengeId}", JsonOptions);

        participation!.Status.Should().Be(SocialChallengeParticipationStatus.Completed);
        participation.ExperiencePointsAwarded.Should().Be(completion.ExperiencePointsAwarded);
        participation.CompletedAt.Should().BeCloseTo(completion.CompletedAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task povuceni_izazov_ne_nudi_nastavak_izvedbe()
    {
        using var client = Factory.CreateClientFor(SocialChallengeExecutionSeed.PlayerWithoutPosition, "explorer");
        var execution = SocialChallengeExecutionSeed.RetiredChallenge;

        var participation = await client.GetFromJsonAsync<SocialChallengeParticipationDto>(
            $"{ChallengesUrl}/{execution.ChallengeId}", JsonOptions);

        participation!.Status.Should().Be(SocialChallengeParticipationStatus.Unavailable);
        participation.ExecutionId.Should().BeNull();
    }
}
