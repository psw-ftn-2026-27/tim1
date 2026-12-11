using Exploration.Application.Tours;
using Exploration.Application.TourSurveys;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSurveyResults;

public sealed class TourSurveyResultsQueries
{
    private readonly ITourSurveyRepository _surveyRepository;
    private readonly ITourSurveyReadRepository _surveyReadRepository;

    public TourSurveyResultsQueries(ITourSurveyRepository surveyRepository, ITourSurveyReadRepository surveyReadRepository)
    {
        _surveyRepository = surveyRepository;
        _surveyReadRepository = surveyReadRepository;
    }

    public async Task<TourSurveyResultsDto> GetTourSurveyResultsAsync(Guid surveyId, Guid authorId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }

        var area = survey.GetMostDemandedArea();
        return new TourSurveyResultsDto(
            survey.Name,
            survey.Description,
            survey.GetDifficultyVotes()
                .OrderBy(vote => vote.Key)
                .Select(vote => new DifficultyVotesDto(vote.Key, vote.Value))
                .ToList(),
            survey.GetTagVotes()
                .OrderByDescending(vote => vote.Value)
                .ThenBy(vote => vote.Key)
                .Select(vote => new TagVotesDto(vote.Key, vote.Value))
                .ToList(),
            survey.GetTransportDistribution()
                .OrderBy(count => count.Key)
                .Select(count => new TransportCountDto(count.Key, count.Value))
                .ToList(),
            survey.Responses
                .Select(response => new CoordinateDto(response.Location.Latitude, response.Location.Longitude))
                .ToList(),
            area is null
                ? null
                : new DemandedAreaDto(new CoordinateDto(area.Center.Latitude, area.Center.Longitude), area.ResponseCount));
    }

    public async Task<TourSuggestionDto?> GetTourSuggestionAsync(Guid surveyId, Guid authorId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }

        var suggestion = survey.GetTourSuggestion();
        return suggestion is null
            ? null
            : new TourSuggestionDto(
                suggestion.Difficulty,
                suggestion.Tags,
                new CoordinateDto(suggestion.Location.Latitude, suggestion.Location.Longitude));
    }

    public async Task<PageResult<TourSurveyAnswerDto>> GetTourSurveyResponsesAsync(Guid surveyId, Guid authorId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var answers = await _surveyReadRepository.GetAnswersByAuthorAsync(surveyId, authorId, page, pageSize);
        if (answers is null)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        return answers;
    }
}
