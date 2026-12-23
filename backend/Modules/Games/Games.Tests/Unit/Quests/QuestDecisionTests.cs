using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Quests;

public sealed class QuestDecisionTests
{
    [Fact]
    public void Publishing_a_submitted_quest_records_one_utc_publication_time()
    {
        var quest = NewQuest();
        QuestReviewTests.SubmitReadyQuest(quest);
        var earliest = DateTime.UtcNow;

        quest.Publish();

        quest.Status.Should().Be(QuestStatus.Published);
        quest.PublishedAt.Should().NotBeNull();
        var publication = quest.PublishedAt.GetValueOrDefault();
        publication.Kind.Should().Be(DateTimeKind.Utc);
        publication.Should().BeOnOrAfter(earliest).And.BeOnOrBefore(DateTime.UtcNow);
    }

    [Theory]
    [InlineData(QuestStatus.Draft)]
    [InlineData(QuestStatus.Returned)]
    [InlineData(QuestStatus.Published)]
    public void Only_a_quest_awaiting_review_can_be_published(QuestStatus status)
    {
        var quest = InState(status);
        var originalTime = quest.PublishedAt;

        var publish = () => quest.Publish();

        publish.Should().Throw<DomainException>();
        quest.Status.Should().Be(status);
        quest.PublishedAt.Should().Be(originalTime);
    }

    [Fact]
    public void Returning_a_submitted_quest_keeps_the_administrators_reason()
    {
        var quest = InState(QuestStatus.SubmittedForReview);

        quest.ReturnForRevision("  Clarify the gate clue.  ");

        quest.Status.Should().Be(QuestStatus.Returned);
        quest.ReturnReason.Should().Be("Clarify the gate clue.");
        quest.PublishedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_reason_with_content_is_required_to_return_a_quest(string? reason)
    {
        var quest = InState(QuestStatus.SubmittedForReview);

        var returnQuest = () => quest.ReturnForRevision(reason);

        returnQuest.Should().Throw<DomainException>();
        quest.Status.Should().Be(QuestStatus.SubmittedForReview);
        quest.ReturnReason.Should().BeNull();
    }

    [Theory]
    [InlineData(QuestStatus.Draft)]
    [InlineData(QuestStatus.Returned)]
    [InlineData(QuestStatus.Published)]
    public void Only_a_quest_awaiting_review_can_be_returned(QuestStatus status)
    {
        var quest = InState(status);
        var originalReason = quest.ReturnReason;
        var originalTime = quest.PublishedAt;

        var returnQuest = () => quest.ReturnForRevision("Clarify the wall clue.");

        returnQuest.Should().Throw<DomainException>();
        quest.Status.Should().Be(status);
        quest.ReturnReason.Should().Be(originalReason);
        quest.PublishedAt.Should().Be(originalTime);
    }

    [Fact]
    public void Resubmitting_a_returned_quest_clears_the_previous_reason()
    {
        var quest = NewQuest();
        var quiz = new Quiz(quest.Name, quest.Description, 0,
            [new QuizQuestion("Which river?", [new("Danube", true), new("Tisa", false)])],
            45.25, 19.85, quest.Id);
        var first = new QuestLocationChallenge(quest.Id, new Location(45.25, 19.85), "Find the gate.", "Look up.", null);
        var second = new QuestLocationChallenge(quest.Id, new Location(45.26, 19.86), "Find the bank.", "Look right.", null);
        QuestLocationChallenge[] challenges = [first, second];
        quest.SetStartingQuiz(quiz.Id);
        quest.AddLocationStep(first.Id);
        quest.AddLocationStep(second.Id);
        var review = new QuestReview();
        review.Submit(quest, quiz, challenges);
        quest.ReturnForRevision("Clarify the gate clue.");

        review.Submit(quest, quiz, challenges);

        quest.Status.Should().Be(QuestStatus.SubmittedForReview);
        quest.ReturnReason.Should().BeNull();
    }

    private static Quest NewQuest() => new(Guid.NewGuid(), "Town walk", "Find the gate.", 10);

    private static Quest InState(QuestStatus status)
    {
        var quest = NewQuest();
        if (status == QuestStatus.Draft)
        {
            return quest;
        }

        QuestReviewTests.SubmitReadyQuest(quest);
        if (status == QuestStatus.Returned)
        {
            quest.ReturnForRevision("Clarify the gate clue.");
        }
        else if (status == QuestStatus.Published)
        {
            quest.Publish();
        }

        return quest;
    }
}
