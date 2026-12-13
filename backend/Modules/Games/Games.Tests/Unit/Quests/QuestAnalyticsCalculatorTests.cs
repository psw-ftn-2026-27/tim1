using FluentAssertions;
using Games.Domain.GeoPositions;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestAttempts;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Xunit;

namespace Games.Tests.Unit.Quests;

public sealed class QuestAnalyticsCalculatorTests
{
    private static readonly DateTime Start = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Analytics_combines_route_steps_across_completed_abandoned_and_active_attempts()
    {
        var (quest, quiz, first, second) = PublishedRoute();
        var tenMinutes = StartAttempt(quest, quiz);
        SolveQuiz(tenMinutes, quiz, 2);
        SolveLocation(tenMinutes, first, 1, 5);
        SolveLocation(tenMinutes, second, 2, 10);

        var twentyMinutes = StartAttempt(quest, quiz);
        SolveQuiz(twentyMinutes, quiz, 4);
        SolveLocation(twentyMinutes, first, 1, 10);
        SolveLocation(twentyMinutes, second, 2, 20);

        var abandonedFirst = StartAttempt(quest, quiz);
        SolveQuiz(abandonedFirst, quiz, 6);
        abandonedFirst.Abandon(Start.AddMinutes(7));

        var abandonedSecond = StartAttempt(quest, quiz);
        SolveQuiz(abandonedSecond, quiz, 8);
        SolveLocation(abandonedSecond, first, 1, 17);
        abandonedSecond.Abandon(Start.AddMinutes(18));

        var active = StartAttempt(quest, quiz);

        var result = new QuestAnalyticsCalculator().Calculate(quest,
            [tenMinutes, twentyMinutes, abandonedFirst, abandonedSecond, active]);

        result.StartedAttempts.Should().Be(5);
        result.ActiveAttempts.Should().Be(1);
        result.CompletionRatePercent.Should().Be(40);
        result.MedianDurationSeconds.Should().Be(900);
        result.MostAbandonedSteps.Select(step => (step.Kind, step.ContentId, step.AbandonmentCount))
            .Should().Equal((QuestAttemptStepKind.Location, first.Id, 1), (QuestAttemptStepKind.Location, second.Id, 1));
        result.Steps.Select(step => (step.Kind, step.ContentId, step.AverageDurationSeconds))
            .Should().Equal(
                (QuestAttemptStepKind.Quiz, quiz.Id, 300d),
                (QuestAttemptStepKind.Location, first.Id, 360d),
                (QuestAttemptStepKind.Location, second.Id, 450d));
    }

    [Fact]
    public void A_route_without_attempts_still_lists_every_step_without_averages()
    {
        var (quest, quiz, first, second) = PublishedRoute();

        var result = new QuestAnalyticsCalculator().Calculate(quest, []);

        result.StartedAttempts.Should().Be(0);
        result.ActiveAttempts.Should().Be(0);
        result.CompletionRatePercent.Should().BeNull();
        result.MedianDurationSeconds.Should().BeNull();
        result.MostAbandonedSteps.Should().BeEmpty();
        result.Steps.Select(step => step.ContentId).Should().Equal(quiz.Id, first.Id, second.Id);
        result.Steps.Should().OnlyContain(step => step.AverageDurationSeconds == null);
    }

    [Fact]
    public void An_attempt_abandoned_at_the_quiz_has_zero_completion_and_counts_as_quiz_abandonment()
    {
        var (quest, quiz, _, _) = PublishedRoute();
        var attempt = StartAttempt(quest, quiz);
        attempt.Abandon(Start.AddMinutes(1));

        var result = new QuestAnalyticsCalculator().Calculate(quest, [attempt]);

        result.CompletionRatePercent.Should().Be(0);
        result.MedianDurationSeconds.Should().BeNull();
        result.MostAbandonedSteps.Should().ContainSingle().Which
            .Should().Be(new QuestStepAnalytics(QuestAttemptStepKind.Quiz, quiz.Id, 0, 1, null));
    }

    private static (Quest, Quiz, QuestLocationChallenge, QuestLocationChallenge) PublishedRoute()
    {
        var quest = new Quest(Guid.NewGuid(), "Three stops", "Start at the square.", 10);
        var quiz = new Quiz(quest.Name, quest.Description, 0,
            [new QuizQuestion("Which gate?", [new("Main gate", true), new("Water gate", false)])], 0, 0, quest.Id);
        var first = new QuestLocationChallenge(quest.Id, new Location(0, 1), "Find the tower.", "Look up.", null);
        var second = new QuestLocationChallenge(quest.Id, new Location(1, 1), "Find the park.", "Look by the river.", null);
        quest.SetStartingQuiz(quiz.Id);
        quest.AddLocationStep(first.Id);
        quest.AddLocationStep(second.Id);
        new QuestReview().Submit(quest, quiz, [first, second]);
        quest.Publish();
        return (quest, quiz, first, second);
    }

    private static QuestAttempt StartAttempt(Quest quest, Quiz quiz) =>
        new(Guid.NewGuid(), quest, quiz, new GeoPosition(0, 0), false, Start);

    private static void SolveQuiz(QuestAttempt attempt, Quiz quiz, int minutes) =>
        attempt.SubmitQuizAnswer(quiz, quiz.Questions[0].Id, 0, Start.AddMinutes(minutes));

    private static void SolveLocation(QuestAttempt attempt, QuestLocationChallenge challenge, int position, int minutes) =>
        attempt.ConfirmLocation(attempt.Steps[position].Id, challenge,
            new GeoPosition(challenge.HiddenLocation.Latitude, challenge.HiddenLocation.Longitude),
            Start.AddMinutes(minutes));
}
