using Exploration.Application.TourSurveyAuthoring;
using Exploration.Application.TourSurveys;
using Exploration.Domain.TourSurveys;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSurveys;

internal sealed class TourSurveyReadRepository : ITourSurveyReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourSurveyReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<TourSurveyDto>> GetByAuthorAsync(Guid authorId)
    {
        return _dbContext.TourSurveys
            .Where(survey => survey.AuthorId == authorId && survey.Status != TourSurveyStatus.Deleted)
            .Select(survey => new TourSurveyDto(survey.Id, survey.Name, survey.Description, survey.Status))
            .ToListAsync();
    }
}
