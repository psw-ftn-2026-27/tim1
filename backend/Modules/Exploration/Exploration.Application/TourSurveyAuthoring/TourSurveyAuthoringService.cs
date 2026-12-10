using Exploration.Application.TourSurveys;
using Exploration.Domain.TourSurveys;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSurveyAuthoring;

public sealed class TourSurveyAuthoringService
{
    private readonly ITourSurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TourSurveyAuthoringService(ITourSurveyRepository surveyRepository, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task CreateAsync(Guid authorId, CreateTourSurveyDto dto)
    {
        var survey = new TourSurvey(authorId, dto.Name, dto.Description);

        _surveyRepository.Add(survey);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CloseAsync(Guid surveyId, Guid authorId)
    {
        var survey = await GetOwnedSurveyAsync(surveyId, authorId);

        survey.Close();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReopenAsync(Guid surveyId, Guid authorId)
    {
        var survey = await GetOwnedSurveyAsync(surveyId, authorId);

        survey.Reopen();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid surveyId, Guid authorId)
    {
        var survey = await GetOwnedSurveyAsync(surveyId, authorId);

        survey.Delete();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourSurvey> GetOwnedSurveyAsync(Guid surveyId, Guid authorId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        return survey;
    }
}
