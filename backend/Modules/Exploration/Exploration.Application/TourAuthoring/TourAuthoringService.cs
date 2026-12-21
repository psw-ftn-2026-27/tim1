using Exploration.Application.Images;
using Exploration.Application.Tours;
using Exploration.Application.TourSurveys;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourAuthoring;

public sealed class TourAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly ITourSurveyRepository _surveyRepository;
    private readonly IImageRepository _imageRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;

    public TourAuthoringService(
        ITourRepository tourRepository,
        ITourSurveyRepository surveyRepository,
        IImageRepository imageRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi)
    {
        _tourRepository = tourRepository;
        _surveyRepository = surveyRepository;
        _imageRepository = imageRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
    }

    public async Task CreateAsync(Guid authorId, CreateTourDto dto)
    {
        var groupSize = new GroupSize(dto.GroupSize.Min, dto.GroupSize.Max);
        var tour = new Tour(authorId, dto.Name, dto.Description, dto.Difficulty, dto.Tags, groupSize);

        _tourRepository.Add(tour);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CreateFromSurveyAsync(Guid authorId, Guid surveyId, CreateTourFromSurveyDto dto)
    {
        var survey = await _surveyRepository.GetByIdAsync(surveyId);
        if (survey is null || survey.AuthorId != authorId)
        {
            throw new NotFoundException($"Survey {surveyId} does not exist.");
        }
        var images = await _imageRepository.GetByIdsAsync([dto.Keypoint.ImageId]);
        var image = images.FirstOrDefault();
        if (image is null)
        {
            throw new NotFoundException($"Image {dto.Keypoint.ImageId} does not exist.");
        }

        var groupSize = new GroupSize(dto.Tour.GroupSize.Min, dto.Tour.GroupSize.Max);
        var tour = new Tour(authorId, dto.Tour.Name, dto.Tour.Description, dto.Tour.Difficulty, dto.Tour.Tags, groupSize, survey.Id);
        tour.AddKeypoint(dto.Keypoint.Name, dto.Keypoint.Description, dto.Keypoint.ImageId, dto.Keypoint.Secret, dto.Keypoint.PubliclyVisible,
            new Coordinate(dto.Keypoint.Location.Latitude, dto.Keypoint.Location.Longitude));
        tour.SetLength(dto.Keypoint.LengthKm);
        image.Attach(authorId);

        _tourRepository.Add(tour);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AddTransportTimeAsync(Guid tourId, Guid authorId, TransportTimeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.AddTransportTime(dto.Transport, dto.Minutes);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task PublishAsync(Guid tourId, Guid authorId, PublishTourDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Publish(dto.Price);
        await _paymentApi.RegisterProductAsync(new ProductRegistrationDto(ProductType.Tour, tour.Id, tour.Name, dto.Price, tour.AuthorId));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReactivateAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Reactivate();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
