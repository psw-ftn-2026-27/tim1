using FluentAssertions;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Quests;

public sealed class QuestReviewTests
{
    [Theory]
    [InlineData(false, true, true, 2)]
    [InlineData(true, false, true, 2)]
    [InlineData(true, true, false, 2)]
    [InlineData(true, true, true, 1)]
    public void An_incomplete_quest_stays_editable_instead_of_going_for_review(
        bool hasQuiz, bool hasLocation, bool hasCompleteQuestion, int challengeCount)
    {
        var quest = new Quest(Guid.NewGuid(), "Town walk", "Find the clock.", 10);
        var quiz = hasQuiz ? StartingQuiz(quest.Id, hasLocation, hasCompleteQuestion) : null;
        if (quiz is not null)
        {
            quest.SetStartingQuiz(quiz.Id);
        }
        var challenges = AddChallenges(quest, challengeCount);

        var submit = () => new QuestReview().Submit(quest, quiz, challenges);

        submit.Should().Throw<DomainException>();
        quest.Status.Should().Be(QuestStatus.Draft);
    }

    internal static void SubmitReadyQuest(Quest quest)
    {
        var quiz = StartingQuiz(quest.Id, true, true);
        quest.SetStartingQuiz(quiz.Id);
        new QuestReview().Submit(quest, quiz, AddChallenges(quest, 2));
    }

    private static Quiz StartingQuiz(Guid questId, bool hasLocation, bool hasCompleteQuestion)
    {
        QuizAnswer[] answers = hasCompleteQuestion ? [new("Clock", true), new("Door", false)] : [];
        return new Quiz("Town walk", "Find the clock.", 0, [new QuizQuestion("What is above the gate?", answers)],
            hasLocation ? 45.25 : null, hasLocation ? 19.85 : null, questId);
    }

    private static QuestLocationChallenge[] AddChallenges(Quest quest, int count)
    {
        var challenges = Enumerable.Range(0, count)
            .Select(_ => new QuestLocationChallenge(quest.Id, new Location(45.25, 19.85), "Find the clock.", "Look up.", null))
            .ToArray();
        foreach (var challenge in challenges)
        {
            quest.AddLocationStep(challenge.Id);
        }

        return challenges;
    }
}
