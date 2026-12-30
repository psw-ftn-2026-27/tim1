using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.StorypointAuthoring;

public sealed class StorypointAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;

    public StorypointAuthoringService(
        ITourRepository tourRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi)
    {
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
    }

    public async Task AddStorypointAsync(Guid tourId, Guid authorId, AddStorypointDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.AddStorypoint(dto.KeypointId, dto.Kind, dto.Name, dto.Story,
            new Coordinate(dto.Location.Latitude, dto.Location.Longitude), dto.RadiusMeters);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UpdateStorypointAsync(Guid tourId, Guid authorId, Guid storypointId, UpdateStorypointDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.UpdateStorypoint(storypointId, dto.KeypointId, dto.Kind, dto.Name, dto.Story,
            new Coordinate(dto.Location.Latitude, dto.Location.Longitude), dto.RadiusMeters);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveStorypointAsync(Guid tourId, Guid authorId, Guid storypointId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var hasBuyers = await _paymentApi.HasAnyPurchaseAsync(ProductType.Tour, tourId);

        tour.RemoveStorypoint(storypointId, hasBuyers);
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
