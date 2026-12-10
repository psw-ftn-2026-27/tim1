using Exploration.Application.TourSurveys;
using Exploration.Domain.Tours;
using Exploration.Domain.TourSurveys;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourSurveyResponding;

public sealed class TourSurveyRespondingService
{
    private readonly ITourSurveyRepository _surveyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TourSurveyRespondingService(ITourSurveyRepository surveyRepository, IUnitOfWork unitOfWork)
    {
        _surveyRepository = surveyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task AddResponseAsync(Guid surveyId, Guid userId, TourSurveyResponseDto dto)
    {
        var survey = await GetSurveyAsync(surveyId);

        survey.AddResponse(userId, dto.Difficulties, dto.Tags, ToCoordinate(dto), dto.Transport);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeResponseAsync(Guid surveyId, Guid userId, TourSurveyResponseDto dto)
    {
        var survey = await GetSurveyAsync(surveyId);

        survey.ChangeResponse(userId, dto.Difficulties, dto.Tags, ToCoordinate(dto), dto.Transport);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteResponseAsync(Guid surveyId, Guid userId)
    {
        var survey = await GetSurveyAsync(surveyId);

        survey.DeleteResponse(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourSurvey> GetSurveyAsync(Guid surveyId)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        return survey;
    }

    private static Coordinate ToCoordinate(TourSurveyResponseDto dto)
    {
        return new Coordinate(dto.Location.Latitude, dto.Location.Longitude);
    }
}
