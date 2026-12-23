using Games.Domain.Images;
using Games.Domain.LocationChallenges;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.Quizzes;
using Shared.Tests;
using QuestReadiness = Games.Domain.Quests.QuestReview;

namespace Games.Tests.Integration.Seeds;

internal static class QuestReviewSeed
{
    public static readonly Quest PendingQuest;
    public static readonly Quiz PendingQuiz;
    public static readonly QuestLocationChallenge BridgeStep;
    public static readonly QuestLocationChallenge SquareStep;
    public static readonly Image SquarePhoto;
    public static readonly Image UnusedPhoto;

    public static readonly Quest PublishedQuest;
    public static readonly Quiz PublishedQuiz;
    public static readonly QuestLocationChallenge TowerStep;
    public static readonly QuestLocationChallenge ParkStep;

    public static object[] All =>
        [PendingQuest, PendingQuiz, BridgeStep, SquareStep, SquarePhoto, UnusedPhoto,
         PublishedQuest, PublishedQuiz, TowerStep, ParkStep];

    static QuestReviewSeed()
    {
        PendingQuest = new Quest(WellKnownUsers.Explorer, "River walk", "Follow the Danube.", 20);
        PendingQuiz = new Quiz(PendingQuest.Name, PendingQuest.Description, 0,
            [new QuizQuestion("Which river?", [new("Danube", true), new("Tisa", false)])],
            45.25, 19.85, PendingQuest.Id);
        SquarePhoto = new Image(800, 600, 1000, PendingQuest.Id);
        UnusedPhoto = new Image(800, 600, 1000, PendingQuest.Id);
        BridgeStep = new QuestLocationChallenge(PendingQuest.Id, new Location(45.25, 19.85),
            "Find the bridge.", "Look right.", null);
        SquareStep = new QuestLocationChallenge(PendingQuest.Id, new Location(45.26, 19.86),
            "Find the square.", null, SquarePhoto.Id);
        PendingQuest.SetStartingQuiz(PendingQuiz.Id);
        PendingQuest.AddLocationStep(BridgeStep.Id);
        PendingQuest.AddLocationStep(SquareStep.Id);
        PendingQuest.ReorderLocationSteps([SquareStep.Id, BridgeStep.Id]);
        new QuestReadiness().Submit(PendingQuest, PendingQuiz, [BridgeStep, SquareStep]);

        PublishedQuest = new Quest(WellKnownUsers.Explorer, "Fortress walk", "Follow the old walls.", 20);
        PublishedQuiz = new Quiz(PublishedQuest.Name, PublishedQuest.Description, 0,
            [new QuizQuestion("Which gate?", [new("Main gate", true), new("Water gate", false)])],
            45.27, 19.87, PublishedQuest.Id);
        TowerStep = new QuestLocationChallenge(PublishedQuest.Id, new Location(45.27, 19.87),
            "Find the tower.", "Look up.", null);
        ParkStep = new QuestLocationChallenge(PublishedQuest.Id, new Location(45.28, 19.88),
            "Find the park.", "Look towards the river.", null);
        PublishedQuest.SetStartingQuiz(PublishedQuiz.Id);
        PublishedQuest.AddLocationStep(TowerStep.Id);
        PublishedQuest.AddLocationStep(ParkStep.Id);
        new QuestReadiness().Submit(PublishedQuest, PublishedQuiz, [TowerStep, ParkStep]);
        PublishedQuest.Publish();
    }
}
