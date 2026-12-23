using Exploration.Application.TourSurveys;

namespace Exploration.Application.TourSurveyAuthoring;

public sealed class TourSurveyAuthoringQueries
{
    private readonly ITourSurveyReadRepository _surveyReadRepository;

    public TourSurveyAuthoringQueries(ITourSurveyReadRepository surveyReadRepository)
    {
        _surveyReadRepository = surveyReadRepository;
    }

    public Task<List<TourSurveyDto>> GetByAuthorAsync(Guid authorId)
    {
        return _surveyReadRepository.GetByAuthorAsync(authorId);
    }
}
