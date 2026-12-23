using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Domain.Quests;

public sealed class QuestReview
{
    public void Submit(Quest quest, Quiz? quiz, IReadOnlyList<QuestLocationChallenge> challenges)
    {
        quest.EnsureEditable();
        if (quiz is null || quiz.Id != quest.QuizId || quiz.QuestId != quest.Id
            || quiz.Latitude is null || quiz.Longitude is null)
        {
            throw new DomainException("A quest needs a starting quiz with a location before review.");
        }

        quiz.EnsureComplete();

        var challengeIds = challenges.Where(challenge => challenge.QuestId == quest.Id)
            .Select(challenge => challenge.Id)
            .ToHashSet();
        if (quest.Steps.Count < 2 || quest.Steps.Any(step => !challengeIds.Contains(step.ChallengeId)))
        {
            throw new DomainException("A quest needs at least two valid location steps before review.");
        }

        quest.SubmitForReview();
    }
}
