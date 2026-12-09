using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Games.Application.QuestManagement;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Integration.QuestManagement;

public sealed class QuestManagementQueryTests : BaseIntegrationTest
{
    private const string Url = "/api/games/quests";

    public QuestManagementQueryTests(GamesApiFactory factory) : base(factory, QuestSeed.All) { }

    [Fact]
    public async Task An_author_reads_the_saved_quiz_and_location_steps_in_order()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var quest = QuestSeed.CompleteDraft;

        var response = await client.GetAsync($"{Url}/{quest.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await response.Content.ReadFromJsonAsync<QuestDetailDto>(JsonOptions);
        detail!.Name.Should().Be(quest.Name);
        detail.Description.Should().Be(quest.Description);
        detail.StartingQuiz!.Latitude.Should().Be(QuestSeed.StartingQuiz.Latitude);
        detail.StartingQuiz.Questions.Should().ContainSingle().Which.Text.Should().Be(QuestSeed.StartingQuiz.Questions[0].Text);
        detail.Steps.Select(step => step.Id).Should().Equal(QuestSeed.ClockStep.Id, QuestSeed.GateStep.Id);
        detail.Steps[0].PhotoId.Should().Be(QuestSeed.ClockPhoto.Id);
        detail.Steps[1].TextClue.Should().Be(QuestSeed.GateStep.TextClue);
    }

    [Fact]
    public async Task An_explorer_sees_only_their_own_quests()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");

        var response = await client.GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var summaries = await response.Content.ReadFromJsonAsync<QuestSummaryDto[]>(JsonOptions);
        summaries!.Select(summary => summary.Id)
            .Should().BeEquivalentTo(new[] { QuestSeed.CompleteDraft.Id, QuestSeed.EmptyDraft.Id, QuestSeed.ReturnedDraft.Id });
    }
}
