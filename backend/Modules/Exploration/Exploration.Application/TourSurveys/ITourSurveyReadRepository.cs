using Exploration.Application.TourSurveyAuthoring;
using Exploration.Application.TourSurveyResponding;
using Shared.Domain;

namespace Exploration.Application.TourSurveys;

public interface ITourSurveyReadRepository
{
    /// <summary>Returns the author's surveys that are not deleted.</summary>
    Task<List<TourSurveyDto>> GetByAuthorAsync(Guid authorId);

    /// <summary>Returns a page of published surveys, in a stable order, marking those the user answered.</summary>
    Task<PageResult<PublishedTourSurveyDto>> GetPublishedAsync(Guid userId, TourSurveyAnswerFilter filter, int page, int pageSize);

    /// <summary>Returns a published survey with the user's own response, or null when it is not published.</summary>
    Task<RespondableTourSurveyDto?> GetPublishedByIdAsync(Guid surveyId, Guid userId);
}
