using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuestPlaying;
using Games.Domain.ChallengeCompletions;
using Games.Domain.QuestAttempts;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestPlaying;

public sealed class QuestPlayingCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/quests/play";
    private static readonly string StartUrl = $"{Url}/{QuestPlayingSeed.Quest.Id}/start";

    public QuestPlayingCommandTests(GamesApiFactory factory) : base(factory, [.. QuestPlayingSeed.All, .. QuestReviewSeed.All]) { }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    public async Task An_explorer_can_start_from_within_the_inclusive_start_radius(double meters)
    {
        var playerId = Guid.NewGuid();
        using var client = Explorer(playerId);
        await SavePositionAsync(client, DegreesForMeters(meters), 0);

        var response = await client.PostAsync(StartUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var attemptId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var attempt = context.QuestAttempts.Single(attempt => attempt.Id == attemptId);
        attempt.PlayerId.Should().Be(playerId);
        attempt.Status.Should().Be(QuestAttemptStatus.Active);
        attempt.Steps.Single(step => step.Position == 0).UnlockedAt.Should().Be(attempt.StartedAt);
        attempt.Steps.Where(step => step.Position > 0).Should().OnlyContain(step => step.UnlockedAt == null);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task An_unavailable_quest_or_unsuitable_position_leaves_no_attempt(bool setPosition, bool published)
    {
        var playerId = Guid.NewGuid();
        using var client = Explorer(playerId);
        var questId = published ? QuestPlayingSeed.Quest.Id : QuestReviewSeed.PendingQuest.Id;
        if (setPosition)
        {
            await SavePositionAsync(client, published ? DegreesForMeters(51) : 45.25, published ? 0 : 19.85);
        }

        var response = await client.PostAsync($"{Url}/{questId}/start", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestAttempts.Any(attempt => attempt.PlayerId == playerId && attempt.QuestId == questId).Should().BeFalse();
    }

    [Fact]
    public async Task Simultaneous_starts_create_only_one_active_attempt()
    {
        var playerId = Guid.NewGuid();
        using var first = Explorer(playerId);
        using var second = Explorer(playerId);
        await SavePositionAsync(first, 0, 0);

        var responses = await Task.WhenAll(first.PostAsync(StartUrl, null), second.PostAsync(StartUrl, null));

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest });
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestAttempts.Where(attempt => attempt.PlayerId == playerId).Should().ContainSingle()
            .Which.Status.Should().Be(QuestAttemptStatus.Active);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_terminal_attempt_does_not_block_a_new_active_attempt(bool completed)
    {
        var old = completed ? QuestPlayingSeed.CompletedAttempt : QuestPlayingSeed.AbandonedAttempt;
        using var client = Explorer(old.PlayerId);
        await SavePositionAsync(client, 0, 0);

        var response = await client.PostAsync(StartUrl, null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var newId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        newId.Should().NotBe(old.Id);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestAttempts.Single(attempt => attempt.Id == newId).Status.Should().Be(QuestAttemptStatus.Active);
        context.QuestAttempts.Single(attempt => attempt.Id == old.Id).Status.Should().Be(old.Status);
    }

    [Fact]
    public async Task The_last_answer_saves_the_answer_and_unlocks_the_first_location_with_zero_points()
    {
        var seed = QuestPlayingSeed.SecondQuestionAttempt;
        using var client = Explorer(seed.PlayerId);
        var question = QuestPlayingSeed.Quiz.Questions[1];

        var response = await client.PostAsJsonAsync($"{AttemptUrl(seed)}/answer", new SubmitQuestQuizAnswerDto(question.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestAttempts.Single(attempt => attempt.Id == seed.Id);
        var answer = stored.Answers.Single(answer => answer.QuestionId == question.Id);
        answer.AnswerIndex.Should().Be(1);
        answer.IsCorrect.Should().BeFalse();
        answer.Position.Should().Be(1);
        stored.QuizExperiencePoints.Should().Be(0);
        stored.Steps.Single(step => step.Position == 0).CompletedAt.Should().Be(answer.AnsweredAt);
        stored.Steps.Single(step => step.Position == 1).UnlockedAt.Should().Be(answer.AnsweredAt);
        stored.Steps.Single(step => step.Position == 2).UnlockedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(25, HttpStatusCode.NoContent)]
    [InlineData(50, HttpStatusCode.NoContent)]
    [InlineData(51, HttpStatusCode.BadRequest)]
    public async Task A_location_can_only_be_confirmed_within_its_inclusive_radius(double meters, HttpStatusCode expected)
    {
        var seed = QuestPlayingSeed.LocationAttempt;
        using var client = Explorer(seed.PlayerId);
        await SavePositionAsync(client, double.RadiansToDegrees(meters / 6_371_000), 1);

        var response = await ConfirmAsync(client, seed, seed.Steps[1].Id);

        response.StatusCode.Should().Be(expected);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestAttempts.Single(attempt => attempt.Id == seed.Id);
        var first = stored.Steps.Single(step => step.Position == 1);
        var second = stored.Steps.Single(step => step.Position == 2);
        if (expected == HttpStatusCode.NoContent)
        {
            first.CompletedAt.Should().NotBeNull();
            second.UnlockedAt.Should().Be(first.CompletedAt);
            var state = await client.GetFromJsonAsync<QuestPlayStateDto>($"{Url}/{seed.QuestId}", JsonOptions);
            state!.Attempt!.CurrentLocationStep!.Id.Should().Be(second.Id);
        }
        else
        {
            (await response.Content.ReadAsStringAsync()).Should().Contain("within 50 m");
            first.CompletedAt.Should().BeNull();
            second.UnlockedAt.Should().BeNull();
        }
    }

    [Fact]
    public async Task Concurrent_final_confirmations_record_completion_and_award_xp_once()
    {
        var seed = QuestPlayingSeed.FinalLocationAttempt;
        using var client = Explorer(seed.PlayerId);
        using var other = Explorer(seed.PlayerId);
        await SavePositionAsync(client, 1, 1);

        var responses = await Task.WhenAll(
            ConfirmAsync(client, seed, seed.Steps[2].Id), ConfirmAsync(other, seed, seed.Steps[2].Id));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestAttempts.Single(attempt => attempt.Id == seed.Id);
        stored.Status.Should().Be(QuestAttemptStatus.Completed);
        stored.CompletedAt.Should().NotBeNull();
        stored.CompletedAt.Should().Be(stored.Steps.Single(step => step.Position == 2).CompletedAt);
        stored.FirstUnsolvedStepId.Should().BeNull();
        stored.AwardedExperiencePoints.Should().Be(25);
        var completion = context.ChallengeCompletions.Single(
            record => record.ChallengeId == seed.QuestId && record.PlayerId == seed.PlayerId);
        completion.ChallengeType.Should().Be(ChallengeType.Quest);
        completion.ExperiencePointsAwarded.Should().Be(25);
        completion.CompletedAt.Should().Be(stored.CompletedAt);
        var state = await client.GetFromJsonAsync<QuestPlayStateDto>($"{Url}/{seed.QuestId}", JsonOptions);
        state!.Attempt!.Status.Should().Be(QuestAttemptStatus.Completed);
        state.Attempt.AwardedExperiencePoints.Should().Be(25);
        state.Attempt.CurrentLocationStep.Should().BeNull();
    }

    [Fact]
    public async Task Replaying_a_completed_quest_saves_the_new_finish_without_awarding_more_xp()
    {
        var prior = QuestPlayingSeed.CompletedAttempt;
        using var client = Explorer(prior.PlayerId);
        await SavePositionAsync(client, 0, 0);
        var start = await client.PostAsync(StartUrl, null);
        start.StatusCode.Should().Be(HttpStatusCode.OK);
        var attemptId = await start.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        foreach (var question in QuestPlayingSeed.Quiz.Questions)
        {
            var answer = await client.PostAsJsonAsync($"{Url}/attempts/{attemptId}/answer",
                new SubmitQuestQuizAnswerDto(question.Id, 0));
            answer.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }
        foreach (var latitude in new[] { 0, 1 })
        {
            await SavePositionAsync(client, latitude, 1);
            var play = await client.GetFromJsonAsync<QuestPlayStateDto>($"{Url}/{prior.QuestId}", JsonOptions);
            var step = play!.Attempt!.CurrentLocationStep!;
            var confirm = await client.PostAsJsonAsync($"{Url}/attempts/{attemptId}/confirm-location",
                new ConfirmQuestLocationDto(step.Id));
            confirm.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        using var context = Factory.CreateContext<GamesDbContext>();
        var replay = context.QuestAttempts.Single(attempt => attempt.Id == attemptId);
        replay.Status.Should().Be(QuestAttemptStatus.Completed);
        replay.AwardedExperiencePoints.Should().Be(0);
        context.ChallengeCompletions.Count(record => record.ChallengeId == prior.QuestId
            && record.PlayerId == prior.PlayerId).Should().Be(1);
    }

    [Fact]
    public async Task Two_confirmations_of_one_location_leave_the_next_location_unresolved()
    {
        var seed = QuestPlayingSeed.LocationAttempt;
        using var first = Explorer(seed.PlayerId);
        using var second = Explorer(seed.PlayerId);
        await SavePositionAsync(first, 0, 1);

        var responses = await Task.WhenAll(ConfirmAsync(first, seed, seed.Steps[1].Id), ConfirmAsync(second, seed, seed.Steps[1].Id));

        responses.Select(response => response.StatusCode).Should().OnlyContain(status => status == HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestAttempts.Single(attempt => attempt.Id == seed.Id);
        var firstStep = stored.Steps.Single(step => step.Position == 1);
        var secondStep = stored.Steps.Single(step => step.Position == 2);
        firstStep.CompletedAt.Should().NotBeNull();
        secondStep.UnlockedAt.Should().Be(firstStep.CompletedAt);
        secondStep.CompletedAt.Should().BeNull();
        stored.Answers.Should().HaveCount(seed.Answers.Count);
        stored.QuizExperiencePoints.Should().Be(seed.QuizExperiencePoints);
    }

    [Fact]
    public async Task Confirmation_of_an_abandoned_attempt_cannot_resolve_the_same_clue_in_the_new_attempt()
    {
        var old = QuestPlayingSeed.OldAttempt;
        var current = QuestPlayingSeed.NewAttempt;
        using var client = Explorer(old.PlayerId);
        await SavePositionAsync(client, 0, 1);

        var response = await ConfirmAsync(client, old, old.Steps[1].Id);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestAttempts.Single(attempt => attempt.Id == old.Id).Status.Should().Be(QuestAttemptStatus.Abandoned);
        var stored = context.QuestAttempts.Single(attempt => attempt.Id == current.Id);
        stored.Steps.Single(step => step.Position == 1).CompletedAt.Should().BeNull();
        stored.Steps.Single(step => step.Position == 2).UnlockedAt.Should().BeNull();
    }

    [Fact]
    public async Task Abandonment_records_the_time_and_the_first_unresolved_step()
    {
        var seed = QuestPlayingSeed.QuizAttempt;
        using var client = Explorer(seed.PlayerId);

        var response = await client.PostAsync($"{AttemptUrl(seed)}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestAttempts.Single(attempt => attempt.Id == seed.Id);
        stored.Status.Should().Be(QuestAttemptStatus.Abandoned);
        stored.AbandonedAt.Should().NotBeNull();
        stored.FirstUnsolvedStepId.Should().Be(seed.Steps[0].Id);
        stored.CompletedAt.Should().BeNull();
        stored.AwardedExperiencePoints.Should().BeNull();
        context.ChallengeCompletions.Any(record => record.ChallengeId == seed.QuestId
            && record.PlayerId == seed.PlayerId).Should().BeFalse();
    }

    [Fact]
    public async Task An_explorer_cannot_change_another_players_attempt()
    {
        var seed = QuestPlayingSeed.QuizAttempt;
        using var client = Explorer(Guid.NewGuid());

        var response = await client.PostAsync($"{AttemptUrl(seed)}/abandon", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestAttempts.Single(attempt => attempt.Id == seed.Id).Status.Should().Be(QuestAttemptStatus.Active);
    }

    [Theory]
    [InlineData("start", false)]
    [InlineData("answer", false)]
    [InlineData("confirm-location", false)]
    [InlineData("abandon", false)]
    [InlineData("start", true)]
    [InlineData("answer", true)]
    [InlineData("confirm-location", true)]
    [InlineData("abandon", true)]
    public async Task Only_a_signed_in_explorer_can_play_a_quest(string action, bool signedIn)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator") : Factory.CreateClient();
        var url = action == "start" ? StartUrl : $"{AttemptUrl(QuestPlayingSeed.QuizAttempt)}/{action}";

        var response = await client.PostAsync(url, null);

        response.StatusCode.Should().Be(signedIn ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized);
    }

    private HttpClient Explorer(Guid id) => Factory.CreateClientFor(id, "explorer");

    private static string AttemptUrl(QuestAttempt attempt) => $"{Url}/attempts/{attempt.Id}";

    private static Task<HttpResponseMessage> ConfirmAsync(HttpClient client, QuestAttempt attempt, Guid stepId) =>
        client.PostAsJsonAsync($"{AttemptUrl(attempt)}/confirm-location", new ConfirmQuestLocationDto(stepId));

    private static double DegreesForMeters(double meters) =>
        Math.BitDecrement(meters / 6_371_000 * 180 / Math.PI);

    private static async Task SavePositionAsync(HttpClient client, double latitude, double longitude)
    {
        using var response = await client.PutAsJsonAsync("/api/exploration/user-positions/mine", new { latitude, longitude });
        response.EnsureSuccessStatusCode();
    }
}
