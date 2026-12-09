using Games.Application.QuestManagement;
using Games.Application.Quests;
using Games.Application.QuizManagement;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.Quests;

internal sealed class QuestReadRepository : IQuestReadRepository
{
    private readonly GamesDbContext _dbContext;

    public QuestReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<QuestSummaryDto>> GetMyQuestsAsync(Guid authorId)
    {
        return await _dbContext.Quests.Where(quest => quest.AuthorId == authorId)
            .OrderBy(quest => quest.Name)
            .ThenBy(quest => quest.Id)
            .Select(quest => new QuestSummaryDto(quest.Id, quest.Name, quest.Description, quest.Status))
            .ToListAsync();
    }

    public async Task<QuestDetailDto?> GetByIdAsync(Guid questId, Guid authorId)
    {
        var ownedQuest = _dbContext.Quests.Where(quest => quest.Id == questId && quest.AuthorId == authorId);
        var details = await ownedQuest.Select(quest => new
        {
            quest.Id, quest.Name, quest.Description, quest.Status, quest.ReturnReason, quest.QuizId
        }).SingleOrDefaultAsync();
        if (details is null)
        {
            return null;
        }

        var quiz = await _dbContext.Quizzes.IgnoreQueryFilters()
            .Where(quiz => quiz.Id == details.QuizId && quiz.QuestId == questId)
            .Select(quiz => new QuestStartingQuizDto(quiz.Latitude, quiz.Longitude,
                quiz.Questions.OrderBy(question => question.Position)
                    .Select(question => new QuizQuestionDto(question.Id, question.Text,
                        question.Answers.Select(answer => new QuizAnswerDto(answer.Text, answer.IsCorrect)).ToList()))
                    .ToList()))
            .SingleOrDefaultAsync();

        var steps = await ownedQuest.SelectMany(quest => quest.Steps)
            .Join(_dbContext.QuestLocationChallenges.Where(challenge => challenge.QuestId == questId),
                step => step.ChallengeId, challenge => challenge.Id,
                (step, challenge) => new { step.Position, Challenge = challenge })
            .OrderBy(step => step.Position)
            .Select(step => new QuestLocationStepDto(
                step.Challenge.Id, step.Position, step.Challenge.HiddenLocation.Latitude,
                step.Challenge.HiddenLocation.Longitude, step.Challenge.Task, step.Challenge.TextClue,
                step.Challenge.PhotoId))
            .ToListAsync();

        return new QuestDetailDto(details.Id, details.Name, details.Description, details.Status,
            details.ReturnReason, quiz, steps);
    }
}
