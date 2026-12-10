using Exploration.Application.TourSurveyAuthoring;

namespace Exploration.Application.TourSurveys;

public interface ITourSurveyReadRepository
{
    /// <summary>Returns the author's surveys that are not deleted.</summary>
    Task<List<TourSurveyDto>> GetByAuthorAsync(Guid authorId);
}
