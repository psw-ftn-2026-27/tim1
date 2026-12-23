using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Application.UserPositions;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourExecuting;

public sealed class TourExecutingService
{
    private readonly ITourExecutionRepository _executionRepository;
    private readonly ITourRepository _tourRepository;
    private readonly IUserPositionRepository _userPositionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;
    private readonly TourExecutionStarter _starter;

    public TourExecutingService(
        ITourExecutionRepository executionRepository,
        ITourRepository tourRepository,
        IUserPositionRepository userPositionRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi,
        TourExecutionStarter starter)
    {
        _executionRepository = executionRepository;
        _tourRepository = tourRepository;
        _userPositionRepository = userPositionRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
        _starter = starter;
    }

    public async Task<Guid> StartAsync(Guid touristId, StartTourExecutionDto dto)
    {
        var purchased = await _paymentApi.HasPurchasedAsync(touristId, ProductType.Tour, dto.TourId);
        var existingExecutions = await _executionRepository.GetByTouristAndTourAsync(touristId, dto.TourId);
        var startPosition = await GetSavedPositionAsync(touristId);

        var execution = _starter.Start(touristId, dto.TourId, startPosition, purchased, existingExecutions);

        _executionRepository.Add(execution);
        await _unitOfWork.SaveChangesAsync();
        return execution.Id;
    }

    public async Task CheckPositionAsync(Guid touristId, Guid executionId)
    {
        var execution = await GetOwnExecutionAsync(touristId, executionId);
        var position = await GetSavedPositionAsync(touristId);
        var tour = await GetTourAsync(execution.TourId);

        execution.CheckPosition(position, tour.Keypoints);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task CompleteAsync(Guid touristId, Guid executionId)
    {
        var execution = await GetOwnExecutionAsync(touristId, executionId);
        var tour = await GetTourAsync(execution.TourId);

        execution.Complete(tour.Keypoints);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AbandonAsync(Guid touristId, Guid executionId)
    {
        var execution = await GetOwnExecutionAsync(touristId, executionId);

        execution.Abandon();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourExecution> GetOwnExecutionAsync(Guid touristId, Guid executionId)
    {
        var execution = await _executionRepository.GetByIdAsync(executionId);
        if (execution is null || execution.TouristId != touristId)
        {
            throw new NotFoundException($"Tour execution {executionId} does not exist.");
        }
        return execution;
    }

    // The position the tourist last saved in the position simulator is the only source of their position.
    private async Task<Coordinate> GetSavedPositionAsync(Guid touristId)
    {
        var position = await _userPositionRepository.GetByUserIdAsync(touristId);
        if (position is null)
        {
            throw new NotFoundException("The tourist has no saved position yet.");
        }
        return new Coordinate(position.Latitude, position.Longitude);
    }

    private async Task<Tour> GetTourAsync(Guid tourId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
