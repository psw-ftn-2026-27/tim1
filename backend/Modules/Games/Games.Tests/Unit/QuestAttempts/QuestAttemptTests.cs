using FluentAssertions;
using Games.Domain.GeoPositions;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestAttempts;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.QuestAttempts;

public sealed class QuestAttemptTests
{
    private static readonly DateTime Start = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Starting_a_quest_unlocks_only_the_quiz_at_the_start_time()
    {
        var (quest, quiz, _, _) = Route();
        var playerId = Guid.NewGuid();

        var attempt = new QuestAttempt(playerId, quest, quiz, new GeoPosition(0, 0), false, Start);

        attempt.Status.Should().Be(QuestAttemptStatus.Active);
        attempt.PlayerId.Should().Be(playerId);
        attempt.StartedAt.Should().Be(Start);
        attempt.Steps.Select(step => step.Kind).Should()
            .Equal(QuestAttemptStepKind.Quiz, QuestAttemptStepKind.Location, QuestAttemptStepKind.Location);
        attempt.Steps.Select(step => step.UnlockedAt).Should().Equal(Start, null, null);
    }

    [Fact]
    public void An_answer_to_a_future_question_keeps_the_quiz_at_the_first_question()
    {
        var (quest, quiz, _, _) = Route();
        var attempt = StartAttempt(quest, quiz);

        var answer = () => attempt.SubmitQuizAnswer(quiz, quiz.Questions[1].Id, 0, Start.AddMinutes(1));

        answer.Should().Throw<DomainException>();
        attempt.Answers.Should().BeEmpty();
        attempt.Steps[1].UnlockedAt.Should().BeNull();
        attempt.QuizExperiencePoints.Should().BeNull();
    }

    [Fact]
    public void The_last_answer_unlocks_the_first_location_even_with_zero_correct_answers()
    {
        var (quest, quiz, _, _) = Route();
        var attempt = StartAttempt(quest, quiz);
        attempt.SubmitQuizAnswer(quiz, quiz.Questions[0].Id, 1, Start.AddMinutes(1));
        var now = Start.AddMinutes(2);

        attempt.SubmitQuizAnswer(quiz, quiz.Questions[1].Id, 1, now);

        attempt.Answers.Select(answer => answer.IsCorrect).Should().Equal(false, false);
        attempt.Answers.Select(answer => answer.Position).Should().Equal(0, 1);
        attempt.QuizExperiencePoints.Should().Be(0);
        attempt.Steps[0].CompletedAt.Should().Be(now);
        attempt.Steps[1].UnlockedAt.Should().Be(now);
        attempt.Steps[2].UnlockedAt.Should().BeNull();
    }

    [Fact]
    public void A_duplicate_confirmation_keeps_the_original_step_times_and_experience_points()
    {
        var (quest, quiz, first, _) = Route();
        var attempt = StartAttempt(quest, quiz);
        AnswerQuiz(attempt, quiz);
        var firstSolvedAt = Start.AddMinutes(3);
        attempt.ConfirmLocation(attempt.Steps[1].Id, first, new GeoPosition(0, 1), firstSolvedAt);

        attempt.ConfirmLocation(attempt.Steps[1].Id, first, null, Start.AddMinutes(4));

        attempt.Steps[1].CompletedAt.Should().Be(firstSolvedAt);
        attempt.Steps[2].UnlockedAt.Should().Be(firstSolvedAt);
        attempt.Steps[2].CompletedAt.Should().BeNull();
        attempt.QuizExperiencePoints.Should().Be(0);
    }

    [Fact]
    public void A_future_location_step_cannot_be_confirmed()
    {
        var (quest, quiz, _, second) = Route();
        var attempt = StartAttempt(quest, quiz);
        AnswerQuiz(attempt, quiz);

        var confirm = () => attempt.ConfirmLocation(
            attempt.Steps[2].Id, second, new GeoPosition(1, 1), Start.AddMinutes(3));

        confirm.Should().Throw<DomainException>();
        attempt.Steps[1].CompletedAt.Should().BeNull();
        attempt.Steps[2].UnlockedAt.Should().BeNull();
        attempt.QuizExperiencePoints.Should().Be(0);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(50)]
    public void A_location_step_accepts_positions_within_the_inclusive_fifty_meter_radius(double meters)
    {
        var (quest, quiz, first, _) = Route();
        var attempt = StartAttempt(quest, quiz);
        AnswerQuiz(attempt, quiz);
        var now = Start.AddMinutes(3);
        var position = new GeoPosition(double.RadiansToDegrees(meters / 6_371_000), 1);

        attempt.ConfirmLocation(attempt.Steps[1].Id, first, position, now);

        attempt.Steps[1].CompletedAt.Should().Be(now);
        attempt.Steps[2].UnlockedAt.Should().Be(now);
    }

    [Fact]
    public void A_position_outside_fifty_meters_keeps_the_current_step_unresolved()
    {
        var (quest, quiz, first, _) = Route();
        var attempt = StartAttempt(quest, quiz);
        AnswerQuiz(attempt, quiz);
        var position = new GeoPosition(double.RadiansToDegrees(51d / 6_371_000), 1);

        var confirm = () => attempt.ConfirmLocation(attempt.Steps[1].Id, first, position, Start.AddMinutes(3));

        confirm.Should().Throw<DomainException>().WithMessage("*within 50 m*");
        attempt.Steps[1].CompletedAt.Should().BeNull();
        attempt.Steps[2].UnlockedAt.Should().BeNull();
    }

    [Fact]
    public void The_last_location_finishes_the_attempt_at_the_step_completion_time()
    {
        var (quest, quiz, first, second) = Route();
        var attempt = StartAttempt(quest, quiz);
        AnswerQuiz(attempt, quiz);
        attempt.ConfirmLocation(attempt.Steps[1].Id, first, new GeoPosition(0, 1), Start.AddMinutes(3));
        var now = Start.AddMinutes(4);

        attempt.ConfirmLocation(attempt.Steps[2].Id, second, new GeoPosition(1, 1), now);

        attempt.Status.Should().Be(QuestAttemptStatus.Completed);
        attempt.Steps[2].CompletedAt.Should().Be(now);
        attempt.CompletedAt.Should().Be(now);
        attempt.FirstUnsolvedStepId.Should().BeNull();
    }

    [Fact]
    public void Abandoning_before_answering_records_the_quiz_as_the_first_unresolved_step()
    {
        var (quest, quiz, _, _) = Route();
        var attempt = StartAttempt(quest, quiz);
        var now = Start.AddMinutes(1);

        attempt.Abandon(now);

        attempt.Status.Should().Be(QuestAttemptStatus.Abandoned);
        attempt.AbandonedAt.Should().Be(now);
        attempt.FirstUnsolvedStepId.Should().Be(attempt.Steps[0].Id);
        attempt.CompletedAt.Should().BeNull();
    }

    [Fact]
    public void An_abandoned_attempt_cannot_progress_through_an_unresolved_location()
    {
        var (quest, quiz, first, _) = Route();
        var attempt = StartAttempt(quest, quiz);
        AnswerQuiz(attempt, quiz);
        var abandonedAt = Start.AddMinutes(3);
        attempt.Abandon(abandonedAt);

        var confirm = () => attempt.ConfirmLocation(
            attempt.Steps[1].Id, first, new GeoPosition(0, 1), Start.AddMinutes(4));

        confirm.Should().Throw<DomainException>();
        attempt.AbandonedAt.Should().Be(abandonedAt);
        attempt.FirstUnsolvedStepId.Should().Be(attempt.Steps[1].Id);
        attempt.Steps[1].CompletedAt.Should().BeNull();
    }

    private static (Quest Quest, Quiz Quiz, QuestLocationChallenge First, QuestLocationChallenge Second) Route()
    {
        var quest = new Quest(Guid.NewGuid(), "Find the arch", "Start in the square.", 25);
        var quiz = new Quiz(quest.Name, quest.Description, 0,
            [new QuizQuestion("Which colour?", [new("Red", true), new("Blue", false)]),
             new QuizQuestion("Which shape?", [new("Square", true), new("Circle", false)])],
            0, 0, quest.Id);
        var first = new QuestLocationChallenge(quest.Id, new Location(0, 1), "Find the gate.", "Look up.", null);
        var second = new QuestLocationChallenge(quest.Id, new Location(1, 1), "Find the bank.", "Look right.", null);
        quest.SetStartingQuiz(quiz.Id);
        quest.AddLocationStep(first.Id);
        quest.AddLocationStep(second.Id);
        new QuestReview().Submit(quest, quiz, [first, second]);
        quest.Publish();
        return (quest, quiz, first, second);
    }

    private static QuestAttempt StartAttempt(Quest quest, Quiz quiz) =>
        new(Guid.NewGuid(), quest, quiz, new GeoPosition(0, 0), false, Start);

    private static void AnswerQuiz(QuestAttempt attempt, Quiz quiz)
    {
        attempt.SubmitQuizAnswer(quiz, quiz.Questions[0].Id, 1, Start.AddMinutes(1));
        attempt.SubmitQuizAnswer(quiz, quiz.Questions[1].Id, 1, Start.AddMinutes(2));
    }
}
