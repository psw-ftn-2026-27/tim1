using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.QuestPlaying;
using Games.Domain.QuestAttempts;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestPlaying;

public sealed class QuestPlayingQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/quests/play";

    public QuestPlayingQueryTests(GamesApiFactory factory) : base(factory, [.. QuestPlayingSeed.All, .. QuestReviewSeed.All]) { }

    [Fact]
    public async Task An_explorer_sees_only_published_quests_and_the_start_positions()
    {
        using var client = Explorer(Guid.NewGuid());

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<PageResult<PublishedQuestDto>>(JsonOptions);
        page!.Items.Select(quest => quest.Id).Should().BeEquivalentTo(new[] { QuestPlayingSeed.Quest.Id, QuestReviewSeed.PublishedQuest.Id });
        var quest = page.Items.Single(quest => quest.Id == QuestPlayingSeed.Quest.Id);
        quest.Latitude.Should().Be(0);
        quest.Longitude.Should().Be(0);
    }

    [Fact]
    public async Task A_saved_quiz_answer_resumes_at_the_next_question_without_correct_answers()
    {
        var attempt = QuestPlayingSeed.SecondQuestionAttempt;
        using var client = Explorer(attempt.PlayerId);

        var response = await client.GetAsync($"{Url}/{attempt.QuestId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var state = document.RootElement.GetProperty("attempt");
        var question = state.GetProperty("currentQuestion");
        question.GetProperty("id").GetGuid().Should().Be(QuestPlayingSeed.Quiz.Questions[1].Id);
        question.GetProperty("number").GetInt32().Should().Be(2);
        question.GetProperty("answers").EnumerateArray().Should().OnlyContain(answer => answer.ValueKind == JsonValueKind.String);
        question.GetRawText().Should().NotContain("isCorrect");
        state.GetProperty("currentLocationStep").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Only_the_current_location_clue_is_disclosed_with_no_hidden_coordinates()
    {
        var attempt = QuestPlayingSeed.LocationAttempt;
        using var client = Explorer(attempt.PlayerId);

        var response = await client.GetAsync($"{Url}/{attempt.QuestId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var state = document.RootElement.GetProperty("attempt");
        var clue = state.GetProperty("currentLocationStep");
        clue.GetProperty("task").GetString().Should().Be(QuestPlayingSeed.FirstClue.Task);
        clue.GetProperty("photoId").GetGuid().Should().Be(QuestPlayingSeed.FirstPhoto.Id);
        clue.GetRawText().Should().NotContain("latitude").And.NotContain("longitude").And.NotContain("hiddenLocation");
        state.GetRawText().Should().NotContain(QuestPlayingSeed.SecondClue.Task)
            .And.NotContain(QuestPlayingSeed.SecondPhoto.Id.ToString());
        state.GetProperty("currentQuestion").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_terminal_attempt_exposes_only_its_outcome(bool completed)
    {
        var attempt = completed ? QuestPlayingSeed.CompletedAttempt : QuestPlayingSeed.AbandonedAttempt;
        using var client = Explorer(attempt.PlayerId);

        var response = await client.GetAsync($"{Url}/{attempt.QuestId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var state = await response.Content.ReadFromJsonAsync<QuestPlayStateDto>(JsonOptions);
        state!.Attempt!.Status.Should().Be(attempt.Status);
        state.Attempt.CompletedAt.Should().Be(attempt.CompletedAt);
        state.Attempt.AbandonedAt.Should().Be(attempt.AbandonedAt);
        state.Attempt.CurrentQuestion.Should().BeNull();
        state.Attempt.CurrentLocationStep.Should().BeNull();
    }

    [Fact]
    public async Task The_owner_can_read_the_photo_of_the_current_location()
    {
        var attempt = QuestPlayingSeed.LocationAttempt;
        using var client = Explorer(attempt.PlayerId);

        var response = await client.GetAsync(PhotoUrl(attempt, 1, QuestPlayingSeed.FirstPhoto.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsByteArrayAsync()).Should().Equal(GamesApiFactory.SeededImageContent);
    }

    [Theory]
    [InlineData("another")]
    [InlineData("future")]
    [InlineData("different")]
    [InlineData("resolved")]
    [InlineData("abandoned")]
    public async Task Photos_cannot_be_read_outside_the_current_active_step(string scenario)
    {
        var attempt = scenario switch
        {
            "resolved" => QuestPlayingSeed.FinalLocationAttempt,
            "abandoned" => QuestPlayingSeed.OldAttempt,
            _ => QuestPlayingSeed.LocationAttempt,
        };
        var playerId = scenario == "another" ? Guid.NewGuid() : attempt.PlayerId;
        var position = scenario == "future" ? 2 : 1;
        var photo = scenario is "future" or "different" ? QuestPlayingSeed.SecondPhoto : QuestPlayingSeed.FirstPhoto;
        using var client = Explorer(playerId);

        var response = await client.GetAsync(PhotoUrl(attempt, position, photo.Id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private HttpClient Explorer(Guid id) => Factory.CreateClientFor(id, "explorer");

    private static string PhotoUrl(QuestAttempt attempt, int position, Guid photoId) =>
        $"{Url}/attempts/{attempt.Id}/steps/{attempt.Steps[position].Id}/photos/{photoId}";
}
