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
        var tour = await GetTourAsync(dto.TourId);
        var startPosition = await GetSavedPositionAsync(touristId);

        return await _executionRepository.WithTourExecutionLockAsync(touristId, dto.TourId, async () =>
        {
            var existingExecutions = await _executionRepository.GetByTouristAndTourAsync(touristId, dto.TourId);
            var execution = _starter.Start(touristId, dto.TourId, startPosition, purchased, existingExecutions, tour.Keypoints);
            _executionRepository.Add(execution);
            await _unitOfWork.SaveChangesAsync();
            return execution.Id;
        });
    }

    public Task CheckPositionAsync(Guid touristId, Guid executionId)
        => ChangeExecutionAsync(touristId, executionId, async execution =>
        {
            var position = await GetSavedPositionAsync(touristId);
            var tour = await GetTourAsync(execution.TourId);
            execution.CheckPosition(position, tour.Keypoints, tour.Storypoints);
        });

    public Task CompleteAsync(Guid touristId, Guid executionId)
        => ChangeExecutionAsync(touristId, executionId, async execution =>
        {
            var tour = await GetTourAsync(execution.TourId);
            execution.Complete(tour.Keypoints);
        });

    public Task AbandonAsync(Guid touristId, Guid executionId)
        => ChangeExecutionAsync(touristId, executionId, execution =>
        {
            execution.Abandon();
            return Task.CompletedTask;
        });

    private async Task ChangeExecutionAsync(Guid touristId, Guid executionId, Func<TourExecution, Task> change)
    {
        var tourId = await _executionRepository.GetOwnedTourIdAsync(touristId, executionId)
            ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");

        await _executionRepository.WithTourExecutionLockAsync(touristId, tourId, async () =>
        {
            var execution = await _executionRepository.GetByIdAsync(executionId)
                ?? throw new NotFoundException($"Tour execution {executionId} does not exist.");
            await change(execution);
            return await _unitOfWork.SaveChangesAsync();
        });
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
