using Exploration.Domain.TourSurveys;

namespace Exploration.Application.TourSurveys;

public interface ITourSurveyRepository
{
    Task<TourSurvey?> GetByIdAsync(Guid id);
    void Add(TourSurvey survey);
}
