using Games.Application.QuestManagement;
using Games.Application.QuestReview;
using Games.Application.QuestPlaying;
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
        return details is null ? null : new QuestDetailDto(details.Id, details.Name, details.Description, details.XpReward, details.Status,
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
            .Select(quest => new QuestReviewSummaryDto(quest.Id, quest.Name, quest.Description, quest.AuthorId, ""))
            .ToListAsync();

        return new PageResult<QuestReviewSummaryDto>(items, totalCount);
    }

    public Task<QuestReviewDetailDto?> GetForReviewAsync(Guid questId)
    {
        return GetDetailsAsync(questId, _dbContext.Quests.Where(quest =>
            quest.Status == QuestStatus.SubmittedForReview || quest.Status == QuestStatus.Returned
            || quest.Status == QuestStatus.Published));
    }

    public async Task<PageResult<PublishedQuestDto>> GetPublishedAsync(int page, int pageSize)
    {
        var published = PublishedQuests();
        var totalCount = await published.CountAsync();
        var offset = (long)(page - 1) * pageSize;
        if (offset >= totalCount)
        {
            return new PageResult<PublishedQuestDto>([], totalCount);
        }

        var items = await published.OrderBy(quest => quest.Name)
            .ThenBy(quest => quest.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .Select(quest => new PublishedQuestDto(quest.Id, quest.Name, quest.Description,
                quest.Latitude, quest.Longitude, quest.XpReward))
            .ToListAsync();
        return new PageResult<PublishedQuestDto>(items, totalCount);
    }

    public Task<PublishedQuestDto?> GetPublishedByIdAsync(Guid questId)
    {
        return PublishedQuests().Where(quest => quest.Id == questId)
            .Select(quest => new PublishedQuestDto(quest.Id, quest.Name, quest.Description,
                quest.Latitude, quest.Longitude, quest.XpReward))
            .SingleOrDefaultAsync();
    }

    private IQueryable<PublishedQuestRow> PublishedQuests()
    {
        return from quest in _dbContext.Quests
               join quiz in _dbContext.Quizzes on quest.QuizId equals quiz.Id
               where quest.Status == QuestStatus.Published && quiz.QuestId == quest.Id
                   && quiz.Latitude != null && quiz.Longitude != null
               select new PublishedQuestRow
               {
                   Id = quest.Id,
                   Name = quest.Name,
                   Description = quest.Description,
                   XpReward = quest.XpReward,
                   Latitude = quiz.Latitude!.Value,
                   Longitude = quiz.Longitude!.Value
               };
    }

    private sealed class PublishedQuestRow
    {
        public Guid Id { get; init; }
        public required string Name { get; init; }
        public required string Description { get; init; }
        public int XpReward { get; init; }
        public double Latitude { get; init; }
        public double Longitude { get; init; }
    }

    private async Task<QuestReviewDetailDto?> GetDetailsAsync(Guid questId, IQueryable<Quest> accessibleQuests)
    {
        var questQuery = accessibleQuests.Where(quest => quest.Id == questId);
        var details = await questQuery.Select(quest => new
        {
            quest.Id, quest.Name, quest.Description, quest.XpReward, quest.AuthorId, quest.Status,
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

        return new QuestReviewDetailDto(details.Id, details.Name, details.Description, details.XpReward, details.AuthorId,
            "", details.Status, details.PublishedAt, details.ReturnReason, quiz, steps);
    }
}
