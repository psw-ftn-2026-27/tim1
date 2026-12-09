using Games.Application.QuestManagement;
using Games.Application.QuestReview;
using Games.Application.Quests;
using Games.Application.QuizManagement;
using Games.Domain.Quests;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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
        var details = await GetDetailsAsync(questId, _dbContext.Quests.Where(quest => quest.AuthorId == authorId));
        return details is null ? null : new QuestDetailDto(details.Id, details.Name, details.Description, details.Status,
            details.ReturnReason, details.StartingQuiz, details.Steps);
    }

    public async Task<PageResult<QuestReviewSummaryDto>> GetPendingAsync(int page, int pageSize)
    {
        var pending = _dbContext.Quests.Where(quest => quest.Status == QuestStatus.SubmittedForReview);

        var totalCount = await pending.CountAsync();
        var offset = (long)(page - 1) * pageSize;
        if (offset >= totalCount)
        {
            return new PageResult<QuestReviewSummaryDto>([], totalCount);
        }

        var items = await pending.OrderBy(quest => quest.Name)
            .ThenBy(quest => quest.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .Select(quest => new QuestReviewSummaryDto(quest.Id, quest.Name, quest.Description, quest.AuthorId))
            .ToListAsync();

        return new PageResult<QuestReviewSummaryDto>(items, totalCount);
    }

    public Task<QuestReviewDetailDto?> GetForReviewAsync(Guid questId)
    {
        return GetDetailsAsync(questId, _dbContext.Quests.Where(quest =>
            quest.Status == QuestStatus.SubmittedForReview || quest.Status == QuestStatus.Returned
            || quest.Status == QuestStatus.Published));
    }

    private async Task<QuestReviewDetailDto?> GetDetailsAsync(Guid questId, IQueryable<Quest> accessibleQuests)
    {
        var questQuery = accessibleQuests.Where(quest => quest.Id == questId);
        var details = await questQuery.Select(quest => new
        {
            quest.Id, quest.Name, quest.Description, quest.AuthorId, quest.Status,
            quest.PublishedAt, quest.ReturnReason, quest.QuizId
        }).SingleOrDefaultAsync();
        if (details is null)
        {
            return null;
        }

        var quiz = await _dbContext.Quizzes
            .Where(quiz => quiz.Id == details.QuizId && quiz.QuestId == questId)
            .Select(quiz => new QuestStartingQuizDto(quiz.Latitude, quiz.Longitude,
                quiz.Questions.OrderBy(question => question.Position)
                    .Select(question => new QuizQuestionDto(question.Id, question.Text,
                        question.Answers.Select(answer => new QuizAnswerDto(answer.Text, answer.IsCorrect)).ToList()))
                    .ToList()))
            .SingleOrDefaultAsync();

        var steps = await questQuery.SelectMany(quest => quest.Steps)
            .Join(_dbContext.QuestLocationChallenges.Where(challenge => challenge.QuestId == questId),
                step => step.ChallengeId, challenge => challenge.Id,
                (step, challenge) => new { step.Position, Challenge = challenge })
            .OrderBy(step => step.Position)
            .Select(step => new QuestLocationStepDto(
                step.Challenge.Id, step.Position, step.Challenge.HiddenLocation.Latitude,
                step.Challenge.HiddenLocation.Longitude, step.Challenge.Task, step.Challenge.TextClue,
                step.Challenge.PhotoId))
            .ToListAsync();

        return new QuestReviewDetailDto(details.Id, details.Name, details.Description, details.AuthorId,
            details.Status, details.PublishedAt, details.ReturnReason, quiz, steps);
    }
}
