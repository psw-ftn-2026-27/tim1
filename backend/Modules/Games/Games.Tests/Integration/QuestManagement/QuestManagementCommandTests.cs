using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuestManagement;
using Games.Application.QuizManagement;
using Games.Domain.Quests;
using Games.Infrastructure.Persistence;
using Games.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestManagement;

public sealed class QuestManagementCommandTests : BaseIntegrationTest
{
    private const string Url = "/api/games/quests";

    public QuestManagementCommandTests(GamesApiFactory factory) : base(factory, QuestSeed.All) { }

    [Fact]
    public async Task An_explorer_creates_a_quest_draft_as_its_author()
    {
        using var client = Explorer();
        var request = new SaveQuestDto("Hill walk", "Find the best view.");

        var response = await client.PostAsJsonAsync(Url, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var questId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var quest = context.Quests.Single(quest => quest.Id == questId);
        quest.AuthorId.Should().Be(WellKnownUsers.Explorer);
        quest.Status.Should().Be(QuestStatus.Draft);
        quest.Name.Should().Be(request.Name);
        quest.Description.Should().Be(request.Description);
    }

    [Fact]
    public async Task Saving_a_starting_quiz_links_it_to_the_quest()
    {
        using var client = Explorer();
        var quest = QuestSeed.EmptyDraft;
        var request = new SaveStartingQuizDto(45.25, 19.85,
            [new QuizQuestionInputDto(null, "What is above the gate?",
                [new QuizAnswerDto("Clock", true), new QuizAnswerDto("Flag", false)])]);

        var response = await client.PutAsJsonAsync($"{Url}/{quest.Id}/starting-quiz", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var quizId = context.Quests.Single(candidate => candidate.Id == quest.Id).QuizId;
        var quiz = context.Quizzes.Single(candidate => candidate.Id == quizId);
        quiz.QuestId.Should().Be(quest.Id);
        quiz.Latitude.Should().Be(request.Latitude);
        quiz.Longitude.Should().Be(request.Longitude);
        quiz.Questions.Should().ContainSingle().Which.Text.Should().Be("What is above the gate?");
    }

    [Fact]
    public async Task Adding_a_location_step_stores_the_challenge_and_its_position()
    {
        using var client = Explorer();
        var quest = QuestSeed.CompleteDraft;
        var request = new SaveQuestLocationStepDto(45.27, 19.87, "Find the stone.", null, QuestSeed.ClockPhoto.Id);

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/steps", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var challengeId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.QuestLocationChallenges.Single(challenge => challenge.Id == challengeId);
        stored.QuestId.Should().Be(quest.Id);
        stored.PhotoId.Should().Be(QuestSeed.ClockPhoto.Id);
        context.Quests.Include(candidate => candidate.Steps).Single(candidate => candidate.Id == quest.Id)
            .Steps.Single(step => step.ChallengeId == challengeId).Position.Should().Be(quest.Steps.Count);
    }

    [Fact]
    public async Task Removing_a_location_step_removes_the_challenge_and_its_reference()
    {
        using var client = Explorer();
        var quest = QuestSeed.CompleteDraft;

        var response = await client.DeleteAsync($"{Url}/{quest.Id}/steps/{QuestSeed.ClockStep.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestLocationChallenges.Any(step => step.Id == QuestSeed.ClockStep.Id).Should().BeFalse();
        var stored = context.Quests.Include(candidate => candidate.Steps).Single(candidate => candidate.Id == quest.Id);
        var remaining = stored.Steps.Should().ContainSingle().Which;
        remaining.ChallengeId.Should().Be(QuestSeed.GateStep.Id);
        remaining.Position.Should().Be(0);
    }

    [Fact]
    public async Task A_failed_database_write_keeps_the_previous_challenges_and_order()
    {
        using var client = Explorer();
        var quest = QuestSeed.CompleteDraft;
        using var before = Factory.CreateContext<GamesDbContext>();
        var previousIds = before.QuestLocationChallenges.Where(challenge => challenge.QuestId == quest.Id)
            .Select(challenge => challenge.Id).ToArray();
        var request = new SaveQuestLocationStepDto(45.27, 19.87, "Find the stone.\0", "By the wall.", null);

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/steps", request);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestLocationChallenges.Where(challenge => challenge.QuestId == quest.Id)
            .Select(challenge => challenge.Id).ToArray().Should().BeEquivalentTo(previousIds);
        var stored = context.Quests.Include(candidate => candidate.Steps).Single(candidate => candidate.Id == quest.Id);
        stored.Steps.OrderBy(step => step.Position).Select(step => step.ChallengeId)
            .Should().Equal(QuestSeed.ClockStep.Id, QuestSeed.GateStep.Id);
    }

    [Fact]
    public async Task Two_simultaneous_location_steps_each_get_their_own_position()
    {
        using var first = Explorer();
        using var second = Explorer();
        var quest = QuestSeed.EmptyDraft;
        var url = $"{Url}/{quest.Id}/steps";
        var firstStep = new SaveQuestLocationStepDto(45.27, 19.87, "Find the first stone.", "By the wall.", null);
        var secondStep = new SaveQuestLocationStepDto(45.28, 19.88, "Find the second stone.", "By the river.", null);

        var responses = await Task.WhenAll(first.PostAsJsonAsync(url, firstStep), second.PostAsJsonAsync(url, secondStep));

        responses.Select(response => response.StatusCode).Should().OnlyContain(status => status == HttpStatusCode.OK);
        var ids = await Task.WhenAll(responses.Select(response => response.Content.ReadFromJsonAsync<Guid>(JsonOptions)));
        using var context = Factory.CreateContext<GamesDbContext>();
        var stored = context.Quests.Include(candidate => candidate.Steps).Single(candidate => candidate.Id == quest.Id);
        stored.Steps.Select(step => step.ChallengeId).Should().BeEquivalentTo(ids);
        stored.Steps.OrderBy(step => step.Position).Select(step => step.Position).Should().Equal(0, 1);
    }

    [Fact]
    public async Task An_explorer_cannot_change_another_authors_quest()
    {
        using var client = Explorer();
        var quest = QuestSeed.AnotherAuthorsDraft;

        var response = await client.PutAsJsonAsync($"{Url}/{quest.Id}", new SaveQuestDto("Changed", "Changed."));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Quests.Single(candidate => candidate.Id == quest.Id).Name.Should().Be(quest.Name);
    }

    [Fact]
    public async Task A_photo_from_another_quest_cannot_be_attached_to_a_location_step()
    {
        using var client = Explorer();
        var quest = QuestSeed.EmptyDraft;
        var request = new SaveQuestLocationStepDto(45.27, 19.87, "Find the stone.", null, QuestSeed.AnotherAuthorsPhoto.Id);

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/steps", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestLocationChallenges.Any(challenge => challenge.QuestId == quest.Id).Should().BeFalse();
    }

    [Fact]
    public async Task A_ready_quest_is_saved_as_submitted_for_review()
    {
        using var client = Explorer();
        var quest = QuestSeed.CompleteDraft;

        var response = await client.PostAsync($"{Url}/{quest.Id}/submit", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.Quests.Single(candidate => candidate.Id == quest.Id).Status.Should().Be(QuestStatus.SubmittedForReview);
    }

    [Fact]
    public async Task A_submitted_quest_rejects_new_steps()
    {
        using var client = Explorer();
        var questId = QuestSeed.CompleteDraft.Id;
        var submission = await client.PostAsync($"{Url}/{questId}/submit", null);
        submission.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var response = await client.PostAsJsonAsync($"{Url}/{questId}/steps",
            new SaveQuestLocationStepDto(45, 19, "Find the tower.", "Look uphill.", null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestLocationChallenges.Count(step => step.QuestId == questId).Should().Be(2);
    }

    [Fact]
    public async Task Editing_quest_details_updates_the_starting_quiz_name_and_instructions()
    {
        using var client = Explorer();
        var quest = QuestSeed.CompleteDraft;
        var request = new SaveQuestDto("Market walk", "Explore the old market.");

        var response = await client.PutAsJsonAsync($"{Url}/{quest.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<GamesDbContext>();
        var quiz = context.Quizzes.Single(candidate => candidate.Id == quest.QuizId);
        quiz.Name.Should().Be(request.Name);
        quiz.Instructions.Should().Be(request.Description);
    }

    [Fact]
    public async Task The_author_can_edit_a_returned_quests_legacy_published_starting_quiz()
    {
        using var client = Explorer();
        var quest = QuestSeed.ReturnedDraft;
        var response = await client.PutAsJsonAsync($"{Url}/{quest.Id}/starting-quiz",
            new SaveStartingQuizDto(46, 20, [new QuizQuestionInputDto(null, "Which bird?",
                [new QuizAnswerDto("Sparrow", true), new QuizAnswerDto("Owl", false)])]));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var stored = Factory.CreateContext<GamesDbContext>();
        var quiz = stored.Quizzes.Single(candidate => candidate.Id == quest.QuizId);
        quiz.Questions.Should().ContainSingle().Which.Text.Should().Be("Which bird?");
        quiz.Latitude.Should().Be(46);
    }

    [Theory]
    [InlineData(91, 19)]
    [InlineData(45, -181)]
    public async Task A_location_step_with_out_of_range_coordinates_is_rejected(double latitude, double longitude)
    {
        using var client = Explorer();
        var quest = QuestSeed.EmptyDraft;
        var request = new SaveQuestLocationStepDto(latitude, longitude, "Find the tower.", "Look uphill.", null);

        var response = await client.PostAsJsonAsync($"{Url}/{quest.Id}/steps", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<GamesDbContext>();
        context.QuestLocationChallenges.Should().NotContain(step => step.QuestId == quest.Id);
    }

    [Theory]
    [InlineData("POST", "", null)]
    [InlineData("PUT", "/quest", null)]
    [InlineData("PUT", "/quest/starting-quiz", null)]
    [InlineData("POST", "/quest/steps", null)]
    [InlineData("PUT", "/quest/steps/step-id", null)]
    [InlineData("DELETE", "/quest/steps/step-id", null)]
    [InlineData("PUT", "/quest/steps/order", null)]
    [InlineData("POST", "/quest/submit", null)]
    [InlineData("POST", "", "administrator")]
    [InlineData("PUT", "/quest", "administrator")]
    [InlineData("PUT", "/quest/starting-quiz", "administrator")]
    [InlineData("POST", "/quest/steps", "administrator")]
    [InlineData("PUT", "/quest/steps/step-id", "administrator")]
    [InlineData("DELETE", "/quest/steps/step-id", "administrator")]
    [InlineData("PUT", "/quest/steps/order", "administrator")]
    [InlineData("POST", "/quest/submit", "administrator")]
    public async Task Only_a_signed_in_explorer_can_change_a_quest(string method, string path, string? role)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);
        using var request = new HttpRequestMessage(new HttpMethod(method),
            Url + path.Replace("/quest", $"/{QuestSeed.CompleteDraft.Id}", StringComparison.Ordinal)
                .Replace("/step-id", $"/{QuestSeed.ClockStep.Id}", StringComparison.Ordinal));

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(role is null ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden);
    }

    private HttpClient Explorer() => Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
}
