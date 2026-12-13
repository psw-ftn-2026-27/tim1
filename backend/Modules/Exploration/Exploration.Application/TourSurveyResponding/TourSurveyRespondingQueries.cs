using Exploration.Application.TourSurveys;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSurveyResponding;

public sealed class TourSurveyRespondingQueries
{
    private readonly ITourSurveyReadRepository _surveyReadRepository;

    public TourSurveyRespondingQueries(ITourSurveyReadRepository surveyReadRepository)
    {
        _surveyReadRepository = surveyReadRepository;
    }

    public Task<PageResult<PublishedTourSurveyDto>> GetPublishedAsync(Guid userId, TourSurveyAnswerFilter filter, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        return _surveyReadRepository.GetPublishedAsync(userId, filter, page, pageSize);
    }

    public async Task<RespondableTourSurveyDto> GetTourSurveyAsync(Guid surveyId, Guid userId)
    {
        var survey = await _surveyReadRepository.GetPublishedByIdAsync(surveyId, userId);
        if (survey is null)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        return survey;
    }
}
