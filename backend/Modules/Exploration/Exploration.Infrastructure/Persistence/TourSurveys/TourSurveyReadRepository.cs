using Exploration.Application.TourSurveyAuthoring;
using Exploration.Application.TourSurveyResponding;
using Exploration.Application.TourSurveyResults;
using Exploration.Application.TourSurveys;
using Exploration.Application.Tours;
using Exploration.Domain.TourSurveys;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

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

    public async Task<PageResult<PublishedTourSurveyDto>> GetPublishedAsync(Guid userId, TourSurveyAnswerFilter filter, int page, int pageSize)
    {
        var surveys = _dbContext.TourSurveys.Where(survey => survey.Status == TourSurveyStatus.Published);
        surveys = filter switch
        {
            TourSurveyAnswerFilter.Answered => surveys.Where(survey => survey.Responses.Any(response => response.UserId == userId)),
            TourSurveyAnswerFilter.Unanswered => surveys.Where(survey => !survey.Responses.Any(response => response.UserId == userId)),
            _ => surveys,
        };
        var totalCount = await surveys.CountAsync();

        // Name then Id gives every survey one fixed place, so a page never reshuffles between visits.
        var items = await surveys
            .OrderBy(survey => survey.Name)
            .ThenBy(survey => survey.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(survey => new PublishedTourSurveyDto(
                survey.Id,
                survey.Name,
                survey.Description,
                survey.Responses.Any(response => response.UserId == userId)))
            .ToListAsync();
        return new PageResult<PublishedTourSurveyDto>(items, totalCount);
    }

    public async Task<RespondableTourSurveyDto?> GetPublishedByIdAsync(Guid surveyId, Guid userId)
    {
        var survey = await _dbContext.TourSurveys
            .Where(survey => survey.Id == surveyId && survey.Status == TourSurveyStatus.Published)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (survey is null)
        {
            return null;
        }

        var response = survey.Responses.FirstOrDefault(response => response.UserId == userId);
        var responseDto = response is null
            ? null
            : new TourSurveyResponseDto(
                response.Difficulties,
                response.Tags,
                new CoordinateDto(response.Location.Latitude, response.Location.Longitude),
                response.Transport);
        return new RespondableTourSurveyDto(survey.Id, survey.Name, survey.Description, responseDto);
    }

    public async Task<PageResult<TourSurveyAnswerDto>?> GetAnswersByAuthorAsync(Guid surveyId, Guid authorId, int page, int pageSize)
    {
        var survey = await _dbContext.TourSurveys
            .Where(survey => survey.Id == surveyId && survey.AuthorId == authorId)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (survey is null)
        {
            return null;
        }

        // Responses live in a JSON column, so the page is cut in memory; Id gives each answer one fixed place.
        var items = survey.Responses
            .OrderBy(response => response.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(response => new TourSurveyAnswerDto(
                response.Difficulties,
                response.Tags,
                new CoordinateDto(response.Location.Latitude, response.Location.Longitude),
                response.Transport))
            .ToList();
        return new PageResult<TourSurveyAnswerDto>(items, survey.Responses.Count);
    }
}
