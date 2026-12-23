using Exploration.Application.TourSurveys;
using Exploration.Domain.TourSurveys;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.TourSurveys;

internal sealed class TourSurveyRepository : ITourSurveyRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourSurveyRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<TourSurvey?> GetByIdAsync(Guid id)
    {
        return _dbContext.TourSurveys.FirstOrDefaultAsync(survey => survey.Id == id);
    }

    public void Add(TourSurvey survey)
    {
        _dbContext.TourSurveys.Add(survey);
    }
}
