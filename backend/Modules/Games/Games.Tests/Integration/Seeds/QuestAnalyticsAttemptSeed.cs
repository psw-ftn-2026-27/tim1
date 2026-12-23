using Games.Domain.GeoPositions;
using Games.Domain.QuestAttempts;

namespace Games.Tests.Integration.Seeds;

internal static class QuestAnalyticsAttemptSeed
{
    private static readonly DateTime Start = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    public static readonly QuestAttempt CompletedInTenMinutes;
    public static readonly QuestAttempt CompletedInTwentyMinutes;
    public static readonly QuestAttempt AbandonedAtFirstLocation;
    public static readonly QuestAttempt AbandonedAtSecondLocation;
    public static readonly QuestAttempt ActiveAtQuiz;

    public static QuestAttempt[] All =>
        [CompletedInTenMinutes, CompletedInTwentyMinutes, AbandonedAtFirstLocation, AbandonedAtSecondLocation, ActiveAtQuiz];

    static QuestAnalyticsAttemptSeed()
    {
        var quest = QuestReviewSeed.PublishedQuest;
        var quiz = QuestReviewSeed.PublishedQuiz;
        var first = QuestReviewSeed.TowerStep;
        var second = QuestReviewSeed.ParkStep;
        var start = new GeoPosition(45.27, 19.87);
        var finish = new GeoPosition(45.28, 19.88);
        var questionId = quiz.Questions[0].Id;

        CompletedInTenMinutes = new QuestAttempt(Guid.NewGuid(), quest, quiz, start, false, Start);
        CompletedInTenMinutes.SubmitQuizAnswer(quiz, questionId, 0, Start.AddMinutes(2));
        CompletedInTenMinutes.ConfirmLocation(CompletedInTenMinutes.Steps[1].Id, first, start, Start.AddMinutes(5));
        CompletedInTenMinutes.ConfirmLocation(CompletedInTenMinutes.Steps[2].Id, second, finish, Start.AddMinutes(10));

        CompletedInTwentyMinutes = new QuestAttempt(Guid.NewGuid(), quest, quiz, start, false, Start);
        CompletedInTwentyMinutes.SubmitQuizAnswer(quiz, questionId, 0, Start.AddMinutes(4));
        CompletedInTwentyMinutes.ConfirmLocation(CompletedInTwentyMinutes.Steps[1].Id, first, start, Start.AddMinutes(10));
        CompletedInTwentyMinutes.ConfirmLocation(CompletedInTwentyMinutes.Steps[2].Id, second, finish, Start.AddMinutes(20));

        AbandonedAtFirstLocation = new QuestAttempt(Guid.NewGuid(), quest, quiz, start, false, Start);
        AbandonedAtFirstLocation.SubmitQuizAnswer(quiz, questionId, 0, Start.AddMinutes(6));
        AbandonedAtFirstLocation.Abandon(Start.AddMinutes(7));

        AbandonedAtSecondLocation = new QuestAttempt(Guid.NewGuid(), quest, quiz, start, false, Start);
        AbandonedAtSecondLocation.SubmitQuizAnswer(quiz, questionId, 0, Start.AddMinutes(8));
        AbandonedAtSecondLocation.ConfirmLocation(AbandonedAtSecondLocation.Steps[1].Id, first, start, Start.AddMinutes(17));
        AbandonedAtSecondLocation.Abandon(Start.AddMinutes(18));

        ActiveAtQuiz = new QuestAttempt(Guid.NewGuid(), quest, quiz, start, false, Start);
    }
}
