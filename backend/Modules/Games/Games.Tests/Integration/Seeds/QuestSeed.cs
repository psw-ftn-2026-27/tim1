using Games.Domain.Images;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class QuestSeed
{
    public static readonly Quest CompleteDraft;
    public static readonly Quiz StartingQuiz;
    public static readonly QuestLocationChallenge ClockStep;
    public static readonly QuestLocationChallenge GateStep;
    public static readonly Image ClockPhoto;
    public static readonly Quest AnotherAuthorsDraft;
    public static readonly Image AnotherAuthorsPhoto;
    public static readonly Quest EmptyDraft;
    public static readonly Quest ReturnedDraft;
    public static readonly Quiz ReturnedQuiz;
    public static readonly QuestLocationChallenge ReturnedTreeStep;
    public static readonly QuestLocationChallenge ReturnedBenchStep;

    public static object[] All =>
        [CompleteDraft, StartingQuiz, ClockStep, GateStep, ClockPhoto, AnotherAuthorsDraft, AnotherAuthorsPhoto,
         EmptyDraft, ReturnedDraft, ReturnedQuiz, ReturnedTreeStep, ReturnedBenchStep];

    static QuestSeed()
    {
        CompleteDraft = new Quest(WellKnownUsers.Explorer, "Town walk", "Explore the old town.");
        StartingQuiz = new Quiz(CompleteDraft.Name, CompleteDraft.Description, 0,
            [new QuizQuestion("What is above the gate?", [new("Clock", true), new("Flag", false)])],
            45.25, 19.85, CompleteDraft.Id);
        CompleteDraft.SetStartingQuiz(StartingQuiz.Id);
        ClockPhoto = new Image(800, 600, 1000, CompleteDraft.Id);
        ClockStep = new QuestLocationChallenge(CompleteDraft.Id, new Location(45.25, 19.85),
            "Find the clock.", null, ClockPhoto.Id);
        GateStep = new QuestLocationChallenge(CompleteDraft.Id, new Location(45.26, 19.86),
            "Find the gate.", "Look for the blue door.", null);
        CompleteDraft.AddLocationStep(ClockStep.Id);
        CompleteDraft.AddLocationStep(GateStep.Id);

        AnotherAuthorsDraft = new Quest(Guid.NewGuid(), "Other town walk", "Explore a different town.");
        AnotherAuthorsPhoto = new Image(800, 600, 1000, AnotherAuthorsDraft.Id);

        EmptyDraft = new Quest(WellKnownUsers.Explorer, "Riverside", "Explore the river.");

        ReturnedDraft = new Quest(WellKnownUsers.Explorer, "Returned walk", "Explore the hills.");
        ReturnedQuiz = new Quiz(ReturnedDraft.Name, ReturnedDraft.Description, 0,
            [new QuizQuestion("Which tree?", [new("Oak", true), new("Beech", false)])],
            45.25, 19.85, ReturnedDraft.Id);
        ReturnedTreeStep = new QuestLocationChallenge(ReturnedDraft.Id, new Location(45.25, 19.85),
            "Find the tree.", "Look uphill.", null);
        ReturnedBenchStep = new QuestLocationChallenge(ReturnedDraft.Id, new Location(45.26, 19.86),
            "Find the bench.", "Look downhill.", null);
        ReturnedDraft.SetStartingQuiz(ReturnedQuiz.Id);
        ReturnedDraft.AddLocationStep(ReturnedTreeStep.Id);
        ReturnedDraft.AddLocationStep(ReturnedBenchStep.Id);
        new QuestReview().Submit(ReturnedDraft, ReturnedQuiz, [ReturnedTreeStep, ReturnedBenchStep]);
        // Reproduce a quiz stored by the earlier submission flow.
        ReturnedQuiz.Publish();
        ReturnedDraft.ReturnForRevision("Clarify the bench clue.");
    }
}
