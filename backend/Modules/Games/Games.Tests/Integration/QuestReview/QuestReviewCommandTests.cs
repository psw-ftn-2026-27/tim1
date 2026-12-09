using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuestManagement;
using Games.Application.QuestReview;
using Games.Application.QuizManagement;
using Games.Domain.Quests;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestReview;

public sealed class QuestReviewCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/quests/review";

    public QuestReviewCommandTests(GamesApiFactory factory) : base(factory, [.. QuestSeed.All, .. QuestReviewSeed.All]) { }

    [Fact]
    public async Task An_administrator_publishes_a_submitted_quest_and_stores_the_utc_time()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;
        var earliest = DateTime.UtcNow.AddSeconds(-1);

        var response = await client.PostAsync($"{Url}/{quest.Id}/publish", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quests.Single(candidate => candidate.Id == quest.Id);
        stored.Status.Should().Be(QuestStatus.Published);
        stored.PublishedAt.Should().NotBeNull();
        var publication = stored.PublishedAt.GetValueOrDefault();
        publication.Kind.Should().Be(DateTimeKind.Utc);
        publication.Should().BeOnOrAfter(earliest).And.BeOnOrBefore(DateTime.UtcNow);
    }

    [Fact]
    public async Task An_administrator_returns_a_submitted_quest_with_a_reason()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;
        const string reason = "Clarify the photo clue.";

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/return", new ReturnQuestForRevisionDto(reason));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quests.Single(candidate => candidate.Id == quest.Id);
        stored.Status.Should().Be(QuestStatus.Returned);
        stored.ReturnReason.Should().Be(reason);
        stored.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task A_blank_reason_does_not_return_a_quest()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/return", new ReturnQuestForRevisionDto("   "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quests.Single(candidate => candidate.Id == quest.Id);
        stored.Status.Should().Be(QuestStatus.SubmittedForReview);
        stored.ReturnReason.Should().BeNull();
        stored.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task A_second_decision_preserves_the_saved_publication()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PublishedQuest;
        using var before = Factory.CreateContext<GamesDbContext>();
        var publishedAt = before.Quests.Single(candidate => candidate.Id == quest.Id).PublishedAt;

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/return", new ReturnQuestForRevisionDto("Reconsider."));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quests.Single(candidate => candidate.Id == quest.Id);
        stored.Status.Should().Be(QuestStatus.Published);
        stored.PublishedAt.Should().Be(publishedAt);
        stored.ReturnReason.Should().BeNull();
    }

    [Fact]
    public async Task Simultaneous_review_decisions_leave_exactly_one_outcome_in_the_database()
    {
        using var publishingClient = Administrator();
        using var returningClient = Administrator();
        var quest = QuestReviewSeed.PendingQuest;
        const string reason = "Clarify the photo clue.";

        var responses = await Task.WhenAll(
            publishingClient.PostAsync($"{Url}/{quest.Id}/publish", null),
            returningClient.PostAsJsonAsync($"{Url}/{quest.Id}/return", new ReturnQuestForRevisionDto(reason)));

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo(new[] { HttpStatusCode.NoContent, HttpStatusCode.BadRequest });
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quests.Single(candidate => candidate.Id == quest.Id);
        if (responses[0].StatusCode == HttpStatusCode.NoContent)
        {
            stored.Status.Should().Be(QuestStatus.Published);
            stored.PublishedAt.Should().NotBeNull();
            stored.ReturnReason.Should().BeNull();
        }
        else
        {
            stored.Status.Should().Be(QuestStatus.Returned);
            stored.ReturnReason.Should().Be(reason);
            stored.PublishedAt.Should().BeNull();
        }
    }

    [Fact]
    public async Task The_author_cannot_change_the_starting_quiz_of_a_published_quest()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quest = QuestReviewSeed.PublishedQuest;
        var quiz = QuestReviewSeed.PublishedQuiz;
        var request = new SaveStartingQuizDto(46, 20,
            [new QuizQuestionInputDto(null, "Which park?", [new("First", true), new("Second", false)])]);

        var response = await client.PutAsJsonAsync($"/api/games/quests/{quest.Id}/starting-quiz", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quizzes.Single(candidate => candidate.Id == quiz.Id);
        stored.Questions[0].Text.Should().Be(quiz.Questions[0].Text);
        stored.Latitude.Should().Be(quiz.Latitude);
        stored.Longitude.Should().Be(quiz.Longitude);
    }

    [Fact]
    public async Task The_author_cannot_change_a_location_step_of_a_published_quest()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var step = QuestReviewSeed.TowerStep;
        var update = new SaveQuestLocationStepDto(46, 20, "Changed task.", "Changed clue.", null);

        var response = await client.PutAsJsonAsync($"/api/games/quests/{step.QuestId}/steps/{step.Id}", update);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestLocationChallenges.Single(candidate => candidate.Id == step.Id);
        stored.Task.Should().Be(step.Task);
        stored.TextClue.Should().Be(step.TextClue);
        stored.HiddenLocation.Should().Be(step.HiddenLocation);
    }

    [Theory]
    [InlineData("publish", false, HttpStatusCode.Unauthorized)]
    [InlineData("publish", true, HttpStatusCode.Forbidden)]
    [InlineData("return", false, HttpStatusCode.Unauthorized)]
    [InlineData("return", true, HttpStatusCode.Forbidden)]
    public async Task Only_a_signed_in_administrator_can_decide_on_a_quest(
        string decision, bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();
        var quest = QuestReviewSeed.PendingQuest;

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/{decision}", new ReturnQuestForRevisionDto("Reason."));

        response.StatusCode.Should().Be(expected);
    }

    [Theory]
    [InlineData("publish")]
    [InlineData("return")]
    public async Task An_administrator_cannot_decide_on_a_quest_that_does_not_exist(string decision)
    {
        using var client = Administrator();
        var missingQuestId = Guid.NewGuid();

        var response = await client.PostAsJsonAsync($"{Url}/{missingQuestId}/{decision}", new ReturnQuestForRevisionDto("Reason."));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Quests.Any(candidate => candidate.Id == missingQuestId).Should().BeFalse();
    }

    private HttpClient Administrator() => Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
}
