using Games.Domain.ChallengeCompletions;
using Games.Domain.GeoPositions;
using Games.Domain.Images;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestAttempts;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using QuestReadiness = Games.Domain.Quests.QuestReview;

namespace Games.Tests.Integration.Seeds;

internal static class QuestPlayingSeed
{
    public static readonly DateTime Now = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);
    public static readonly Quest Quest;
    public static readonly Quiz Quiz;
    public static readonly Image FirstPhoto;
    public static readonly Image SecondPhoto;
    public static readonly QuestLocationChallenge FirstClue;
    public static readonly QuestLocationChallenge SecondClue;
    public static readonly QuestAttempt QuizAttempt;
    public static readonly QuestAttempt SecondQuestionAttempt;
    public static readonly QuestAttempt LocationAttempt;
    public static readonly QuestAttempt FinalLocationAttempt;
    public static readonly QuestAttempt CompletedAttempt;
    public static readonly QuestAttempt AbandonedAttempt;
    public static readonly QuestAttempt OldAttempt;
    public static readonly QuestAttempt NewAttempt;

    private static readonly ChallengeCompletion Completion;

    public static object[] All =>
        [Quest, Quiz, FirstPhoto, SecondPhoto, FirstClue, SecondClue, QuizAttempt, SecondQuestionAttempt,
         LocationAttempt, FinalLocationAttempt, CompletedAttempt, AbandonedAttempt, OldAttempt, NewAttempt, Completion];

    static QuestPlayingSeed()
    {
        Quest = new Quest(Guid.NewGuid(), "Find the three arches", "Start in the square.", 25);
        Quiz = new Quiz(Quest.Name, Quest.Description, 0,
            [new QuizQuestion("Which colour?", [new("Red", true), new("Blue", false)]),
             new QuizQuestion("Which shape?", [new("Square", true), new("Circle", false)])],
            0, 0, Quest.Id);
        FirstPhoto = new Image(800, 600, 1000, Quest.Id);
        SecondPhoto = new Image(800, 600, 1000, Quest.Id);
        FirstClue = new QuestLocationChallenge(Quest.Id, new Location(0, 1), "Find the first arch.",
            "Look by the gate.", FirstPhoto.Id);
        SecondClue = new QuestLocationChallenge(Quest.Id, new Location(1, 1), "Find the second arch.",
            "Look by the fountain.", SecondPhoto.Id);
        Quest.SetStartingQuiz(Quiz.Id);
        Quest.AddLocationStep(FirstClue.Id);
        Quest.AddLocationStep(SecondClue.Id);
        new QuestReadiness().Submit(Quest, Quiz, [FirstClue, SecondClue]);
        Quest.Publish();

        QuizAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);

        SecondQuestionAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);
        SecondQuestionAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[0].Id, 1, Now.AddMinutes(1));

        LocationAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);
        LocationAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[0].Id, 1, Now.AddMinutes(1));
        LocationAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[1].Id, 1, Now.AddMinutes(2));

        FinalLocationAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);
        FinalLocationAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[0].Id, 1, Now.AddMinutes(1));
        FinalLocationAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[1].Id, 1, Now.AddMinutes(2));
        FinalLocationAttempt.ConfirmLocation(FinalLocationAttempt.Steps[1].Id, FirstClue, new GeoPosition(0, 1), Now.AddMinutes(3));

        CompletedAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);
        CompletedAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[0].Id, 1, Now.AddMinutes(1));
        CompletedAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[1].Id, 1, Now.AddMinutes(2));
        CompletedAttempt.ConfirmLocation(CompletedAttempt.Steps[1].Id, FirstClue, new GeoPosition(0, 1), Now.AddMinutes(3));
        CompletedAttempt.ConfirmLocation(CompletedAttempt.Steps[2].Id, SecondClue, new GeoPosition(1, 1), Now.AddMinutes(4));
        Completion = CompletedAttempt.RecordCompletionReward(Quest, false)!;

        AbandonedAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);
        AbandonedAttempt.Abandon(Now.AddMinutes(1));

        OldAttempt = new QuestAttempt(Guid.NewGuid(), Quest, Quiz, new GeoPosition(0, 0), false, Now);
        OldAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[0].Id, 1, Now.AddMinutes(1));
        OldAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[1].Id, 1, Now.AddMinutes(2));
        OldAttempt.Abandon(Now.AddMinutes(3));
        NewAttempt = new QuestAttempt(OldAttempt.PlayerId, Quest, Quiz, new GeoPosition(0, 0), false, Now.AddMinutes(4));
        NewAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[0].Id, 1, Now.AddMinutes(5));
        NewAttempt.SubmitQuizAnswer(Quiz, Quiz.Questions[1].Id, 1, Now.AddMinutes(6));
    }
}
