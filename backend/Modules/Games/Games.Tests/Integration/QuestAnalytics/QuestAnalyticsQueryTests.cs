using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuestAnalytics;
using Games.Domain.QuestAttempts;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestAnalytics;

public sealed class QuestAnalyticsQueryTests : BaseIntegrationTest
{
    public QuestAnalyticsQueryTests(GamesApiFactory factory)
        : base(factory, [
            QuestPlayingSeed.Quest, QuestPlayingSeed.Quiz,
            QuestPlayingSeed.FirstPhoto, QuestPlayingSeed.SecondPhoto,
            QuestPlayingSeed.FirstClue, QuestPlayingSeed.SecondClue,
            .. QuestReviewSeed.All,
            .. QuestAnalyticsAttemptSeed.All
        ]) { }

    [Fact]
    public async Task The_author_reads_analytics_for_a_published_quest()
    {
        var quest = QuestReviewSeed.PublishedQuest;
        var seededAttempts = QuestAnalyticsAttemptSeed.All;
        using var client = Factory.CreateClientFor(quest.AuthorId, "explorer");

        var response = await client.GetAsync(Url(quest.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var analytics = await response.Content.ReadFromJsonAsync<QuestAnalyticsDto>(JsonOptions);
        analytics.Should().NotBeNull();
        analytics!.QuestId.Should().Be(quest.Id);
        analytics.StartedAttemptsCount.Should().Be(seededAttempts.Length);
        analytics.ActiveAttemptsCount.Should().Be(seededAttempts.Count(attempt => attempt.Status == QuestAttemptStatus.Active));
        analytics.CompletionRatePercent.Should().Be(40);
        analytics.MedianDurationSeconds.Should().Be(900);
        analytics.MostAbandonedSteps.Select(step => step.ContentId)
            .Should().Equal(QuestReviewSeed.TowerStep.Id, QuestReviewSeed.ParkStep.Id);
        analytics.MostAbandonedSteps.Should().OnlyContain(step => step.AbandonmentCount == 1);
        analytics.StepAverages.Select(step => (step.ContentId, step.AverageDurationSeconds)).Should().Equal(
            (QuestReviewSeed.PublishedQuiz.Id, 300d), (QuestReviewSeed.TowerStep.Id, 360d), (QuestReviewSeed.ParkStep.Id, 450d));
        analytics.StepAverages.Select(step => step.StepLabel)
            .Should().Equal("Početni kviz", "Lokacijski korak 1", "Lokacijski korak 2");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Analytics_does_not_expose_other_or_missing_quests(bool questExists)
    {
        var id = questExists ? QuestPlayingSeed.Quest.Id : Guid.NewGuid();
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(Url(id));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("startedAttempts")
            .And.NotContain(QuestPlayingSeed.Quest.Name);
    }

    [Fact]
    public async Task The_author_waits_for_publication_before_reading_analytics()
    {
        var quest = QuestReviewSeed.PendingQuest;
        using var client = Factory.CreateClientFor(quest.AuthorId, "explorer");

        var response = await client.GetAsync(Url(quest.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Attempts_from_another_quest_do_not_fill_empty_analytics()
    {
        var quest = QuestPlayingSeed.Quest;
        using var client = Factory.CreateClientFor(quest.AuthorId, "explorer");

        var response = await client.GetAsync(Url(quest.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var analytics = await response.Content.ReadFromJsonAsync<QuestAnalyticsDto>(JsonOptions);
        analytics.Should().NotBeNull();
        analytics!.StartedAttemptsCount.Should().Be(0);
        analytics.ActiveAttemptsCount.Should().Be(0);
        analytics.CompletionRatePercent.Should().BeNull();
        analytics.MedianDurationSeconds.Should().BeNull();
        analytics.MostAbandonedSteps.Should().BeEmpty();
        analytics.StepAverages.Select(step => step.ContentId).Should()
            .Equal(QuestPlayingSeed.Quiz.Id, QuestPlayingSeed.FirstClue.Id, QuestPlayingSeed.SecondClue.Id);
        analytics.StepAverages.Should().OnlyContain(step => step.AverageDurationSeconds == null);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.Unauthorized)]
    [InlineData(true, HttpStatusCode.Forbidden)]
    public async Task Analytics_requires_an_explorer_session(bool administrator, HttpStatusCode expectedStatus)
    {
        using var client = administrator
            ? Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator")
            : Factory.CreateClient();

        var response = await client.GetAsync(Url(QuestPlayingSeed.Quest.Id));

        response.StatusCode.Should().Be(expectedStatus);
    }

    private static string Url(Guid id) => $"/api/games/quests/{id}/analytics";
}
