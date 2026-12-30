using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuestManagement;
using Games.Application.QuestReview;
using Games.Domain.Quests;
using Games.Tests.Integration.Seeds;
using Shared.Domain;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestReview;

public sealed class QuestReviewQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/quests/review";

    public QuestReviewQueryTests(GamesApiFactory factory) : base(factory, [.. QuestSeed.All, .. QuestReviewSeed.All]) { }

    [Fact]
    public async Task The_review_queue_contains_only_submitted_quests_and_the_usernames_of_their_authors()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;

        var response = await client.GetAsync($"{Url}?page=1&pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var queue = await response.Content.ReadFromJsonAsync<PageResult<QuestReviewSummaryDto>>(JsonOptions);
        var expected = QuestReviewSeed.All.OfType<Quest>().Where(candidate => candidate.Status == QuestStatus.SubmittedForReview);
        queue!.TotalCount.Should().Be(expected.Count());
        queue.Items.Should().ContainSingle().Which.Should().Be(
            new QuestReviewSummaryDto(quest.Id, quest.Name, quest.Description, quest.AuthorId, DemoUsers.ExplorerUsername));
    }

    [Fact]
    public async Task A_page_beyond_the_review_queue_is_empty_even_for_a_very_large_page_number()
    {
        using var client = Administrator();

        var response = await client.GetAsync($"{Url}?page={int.MaxValue}&pageSize=100");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var queue = await response.Content.ReadFromJsonAsync<PageResult<QuestReviewSummaryDto>>(JsonOptions);
        queue!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task An_administrator_reads_the_quiz_and_location_steps_in_the_saved_order()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;
        var quiz = QuestReviewSeed.PendingQuiz;

        var response = await client.GetAsync($"{Url}/{quest.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var details = await response.Content.ReadFromJsonAsync<QuestReviewDetailDto>(JsonOptions);
        details!.AuthorId.Should().Be(quest.AuthorId);
        details.AuthorName.Should().Be(DemoUsers.ExplorerUsername);
        details.StartingQuiz!.Latitude.Should().Be(quiz.Latitude);
        details.StartingQuiz.Longitude.Should().Be(quiz.Longitude);
        details.StartingQuiz.Questions.Should().ContainSingle().Which.Answers.Select(answer => answer.IsCorrect)
            .Should().Equal(true, false);
        details.Steps.Select(step => step.Id).Should().Equal(QuestReviewSeed.SquareStep.Id, QuestReviewSeed.BridgeStep.Id);
        details.Steps[0].PhotoId.Should().Be(QuestReviewSeed.SquarePhoto.Id);
        details.Steps[1].TextClue.Should().Be(QuestReviewSeed.BridgeStep.TextClue);
    }

    [Fact]
    public async Task A_published_quest_remains_available_in_the_review_details()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PublishedQuest;

        var response = await client.GetAsync($"{Url}/{quest.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var details = await response.Content.ReadFromJsonAsync<QuestReviewDetailDto>(JsonOptions);
        details!.Status.Should().Be(QuestStatus.Published);
        details.PublishedAt.Should().NotBeNull();
        details.StartingQuiz!.Questions.Should().ContainSingle().Which.Text.Should().Be(QuestReviewSeed.PublishedQuiz.Questions[0].Text);
        details.Steps.Select(step => step.Id).Should().Equal(QuestReviewSeed.TowerStep.Id, QuestReviewSeed.ParkStep.Id);
    }

    [Fact]
    public async Task A_private_draft_cannot_be_read_through_the_review_details()
    {
        using var client = Administrator();

        var response = await client.GetAsync($"{Url}/{QuestSeed.CompleteDraft.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_author_can_read_the_return_reason_of_their_quest()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quest = QuestSeed.ReturnedDraft;

        var response = await client.GetAsync($"/api/games/quests/{quest.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var details = await response.Content.ReadFromJsonAsync<QuestDetailDto>(JsonOptions);
        details!.Status.Should().Be(QuestStatus.Returned);
        details.ReturnReason.Should().Be(quest.ReturnReason);
    }

    [Fact]
    public async Task A_photo_linked_from_a_reviewed_step_can_be_read_by_the_administrator()
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;
        var photo = QuestReviewSeed.SquarePhoto;

        var response = await client.GetAsync($"{Url}/{quest.Id}/photos/{photo.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var contents = await response.Content.ReadAsByteArrayAsync();
        contents.Should().Equal(GamesApiFactory.SeededImageContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_review_exposes_only_photos_linked_to_its_own_steps(bool sameQuest)
    {
        using var client = Administrator();
        var quest = QuestReviewSeed.PendingQuest;
        var photo = sameQuest ? QuestReviewSeed.UnusedPhoto : QuestSeed.ClockPhoto;

        var response = await client.GetAsync($"{Url}/{quest.Id}/photos/{photo.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("", false, HttpStatusCode.Unauthorized)]
    [InlineData("", true, HttpStatusCode.Forbidden)]
    [InlineData("/quest", false, HttpStatusCode.Unauthorized)]
    [InlineData("/quest", true, HttpStatusCode.Forbidden)]
    [InlineData("/quest/photos/photo-id", false, HttpStatusCode.Unauthorized)]
    [InlineData("/quest/photos/photo-id", true, HttpStatusCode.Forbidden)]
    public async Task Only_a_signed_in_administrator_can_read_the_review(
        string path, bool signedIn, HttpStatusCode expected)
    {
        using var client = signedIn ? Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer") : Factory.CreateClient();
        var url = Url + path.Replace("/quest", $"/{QuestReviewSeed.PendingQuest.Id}", StringComparison.Ordinal)
            .Replace("/photo-id", $"/{QuestReviewSeed.SquarePhoto.Id}", StringComparison.Ordinal);

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(expected);
    }

    private HttpClient Administrator() => Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
}
