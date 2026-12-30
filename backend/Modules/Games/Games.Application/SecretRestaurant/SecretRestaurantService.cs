using Exploration.Contracts;
using Games.Application.ChallengeCompletions;
using Games.Application.FoodPlaces;
using Games.Application.GuessingRounds;
using Games.Domain.FoodPlaces;
using Games.Domain.GuessingRounds;
using Games.Domain.LocationChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.SecretRestaurant;

public sealed class SecretRestaurantService
{
    private readonly IFoodPlaceRepository _foodPlaceRepository;
    private readonly IGuessingRoundRepository _roundRepository;
    private readonly IChallengeCompletionRepository _completionRepository;
    private readonly SecretPlaceSelection _selection;
    private readonly DishComparison _comparison;
    private readonly PlaceArrival _arrival;
    private readonly IExplorationApi _explorationApi;
    private readonly IUnitOfWork _unitOfWork;

    public SecretRestaurantService(
        IFoodPlaceRepository foodPlaceRepository,
        IGuessingRoundRepository roundRepository,
        IChallengeCompletionRepository completionRepository,
        SecretPlaceSelection selection,
        DishComparison comparison,
        PlaceArrival arrival,
        IExplorationApi explorationApi,
        IUnitOfWork unitOfWork)
    {
        _foodPlaceRepository = foodPlaceRepository;
        _roundRepository = roundRepository;
        _completionRepository = completionRepository;
        _selection = selection;
        _comparison = comparison;
        _arrival = arrival;
        _explorationApi = explorationApi;
        _unitOfWork = unitOfWork;
    }

    // Starting again on the same day continues the round already started.
    public async Task StartTodayAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        if (await _roundRepository.GetForDayAsync(GuessingRound.DateAt(now), userId) is not null)
        {
            return;
        }

        var secret = _selection.Choose(
            await _foodPlaceRepository.GetAllAsync(),
            await _roundRepository.GetAllOfPlayerAsync(userId),
            Random.Shared);

        _roundRepository.Add(new GuessingRound(userId, secret, now));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task GuessTodayAsync(Guid foodPlaceId, Guid userId)
    {
        var now = DateTime.UtcNow;
        var round = await _roundRepository.GetForDayAsync(GuessingRound.DateAt(now), userId)
            ?? throw new NotFoundException("You have not started today's secret restaurant.");

        var guessed = await GetPlaceAsync(foodPlaceId);
        var secret = await GetPlaceAsync(round.Secret.FoodPlaceId);

        round.Guess(guessed.Id, _comparison.Compare(guessed, secret), now);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RequestDirectionsAsync(Guid roundId, Guid userId)
    {
        var round = await GetRoundAsync(roundId, userId);

        round.RequestDirections();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArriveAsync(Guid roundId, Guid userId)
    {
        var round = await GetRoundAsync(roundId, userId);
        var place = await GetPlaceAsync(round.Secret.FoodPlaceId);
        var position = await _explorationApi.GetCurrentPositionAsync(userId);
        if (position is null)
        {
            throw new DomainException("Set your position before collecting a stamp.");
        }

        var completion = _arrival.Confirm(
            round, place, new Location(position.Latitude, position.Longitude), DateTime.UtcNow);

        _completionRepository.Add(completion);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<GuessingRound> GetRoundAsync(Guid roundId, Guid userId)
    {
        return await _roundRepository.GetOwnedAsync(roundId, userId)
            ?? throw new NotFoundException($"Round {roundId} does not exist.");
    }

    private async Task<FoodPlace> GetPlaceAsync(Guid foodPlaceId)
    {
        return await _foodPlaceRepository.GetByIdAsync(foodPlaceId)
            ?? throw new NotFoundException($"Food place {foodPlaceId} does not exist.");
    }
}
