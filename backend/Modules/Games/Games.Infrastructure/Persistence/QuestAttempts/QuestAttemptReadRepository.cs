using Games.Application.QuestAttempts;
using Games.Application.QuestPlaying;
using Games.Domain.QuestAttempts;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.QuestAttempts;

internal sealed class QuestAttemptReadRepository : IQuestAttemptReadRepository
{
    private readonly GamesDbContext _dbContext;

    public QuestAttemptReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<QuestAttemptStateDto?> GetPlayStateAsync(Guid questId, Guid playerId)
    {
        var attempt = await _dbContext.QuestAttempts
            .Where(attempt => attempt.QuestId == questId && attempt.PlayerId == playerId)
            .OrderByDescending(attempt => attempt.Status == QuestAttemptStatus.Active)
            .ThenByDescending(attempt => attempt.StartedAt)
            .ThenByDescending(attempt => attempt.Id)
            .Select(attempt => new
            {
                attempt.Id,
                attempt.Status,
                attempt.StartedAt,
                attempt.CompletedAt,
                attempt.AbandonedAt,
                attempt.QuizExperiencePoints,
                attempt.AwardedExperiencePoints,
                AnswerCount = attempt.Answers.Count,
                Current = attempt.Steps
                    .Where(step => attempt.Status == QuestAttemptStatus.Active
                        && step.UnlockedAt != null && step.CompletedAt == null)
                    .OrderBy(step => step.Position)
                    .Select(step => new { step.Id, step.Kind, step.ContentId, step.Position })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (attempt is null)
        {
            return null;
        }

        QuestPlayQuestionDto? question = null;
        QuestPlayLocationStepDto? location = null;
        if (attempt.Current is { Kind: QuestAttemptStepKind.Quiz } quizStep)
        {
            question = await GetQuestionAsync(questId, quizStep.ContentId, attempt.AnswerCount);
        }
        else if (attempt.Current is { Kind: QuestAttemptStepKind.Location } locationStep)
        {
            location = await _dbContext.QuestLocationChallenges
                .Where(challenge => challenge.QuestId == questId && challenge.Id == locationStep.ContentId)
                .Select(challenge => new QuestPlayLocationStepDto(locationStep.Id, locationStep.Position,
                    challenge.Task, challenge.TextClue, challenge.PhotoId))
                .SingleOrDefaultAsync();
        }

        return new QuestAttemptStateDto(attempt.Id, attempt.Status, attempt.StartedAt, attempt.CompletedAt,
            attempt.AbandonedAt, attempt.QuizExperiencePoints, attempt.AwardedExperiencePoints, question, location);
    }

    private async Task<QuestPlayQuestionDto?> GetQuestionAsync(Guid questId, Guid quizId, int answerCount)
    {
        var quiz = await _dbContext.Quizzes.Where(quiz => quiz.QuestId == questId && quiz.Id == quizId)
            .Select(quiz => new
            {
                TotalCount = quiz.Questions.Count,
                Current = quiz.Questions.Where(question => question.Position == answerCount)
                    .Select(question => new
                    {
                        question.Id,
                        question.Text,
                        Answers = question.Answers.Select(answer => answer.Text).ToList()
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync();

        return quiz?.Current.SingleOrDefault() is { } question
            ? new QuestPlayQuestionDto(question.Id, question.Text, question.Answers, answerCount + 1, quiz.TotalCount)
            : null;
    }
}
