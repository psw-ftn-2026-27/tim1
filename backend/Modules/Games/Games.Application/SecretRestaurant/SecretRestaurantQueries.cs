using Exploration.Contracts;
using Games.Application.FoodPlaces;
using Games.Application.GuessingRounds;
using Games.Application.Images;
using Games.Application.LocationChallenges;
using Games.Domain.FoodPlaces;
using Games.Domain.GuessingRounds;
using Shared.Domain.Exceptions;

namespace Games.Application.SecretRestaurant;

public sealed class SecretRestaurantQueries
{
    private readonly IFoodPlaceReadRepository _foodPlaceReadRepository;
    private readonly IFoodPlaceRepository _foodPlaceRepository;
    private readonly IGuessingRoundRepository _roundRepository;
    private readonly IGuessingRoundReadRepository _roundReadRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IImageCropper _imageCropper;
    private readonly IExplorationApi _explorationApi;

    public SecretRestaurantQueries(
        IFoodPlaceReadRepository foodPlaceReadRepository,
        IFoodPlaceRepository foodPlaceRepository,
        IGuessingRoundRepository roundRepository,
        IGuessingRoundReadRepository roundReadRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage,
        IImageCropper imageCropper,
        IExplorationApi explorationApi)
    {
        _foodPlaceReadRepository = foodPlaceReadRepository;
        _foodPlaceRepository = foodPlaceRepository;
        _roundRepository = roundRepository;
        _roundReadRepository = roundReadRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
        _imageCropper = imageCropper;
        _explorationApi = explorationApi;
    }

    public async Task<SecretRestaurantDto> GetTodayAsync(Guid userId)
    {
        var places = await _foodPlaceReadRepository.GetGuessableAsync();
        if (places.Count < SecretPlaceSelection.MinPlaceCount)
        {
            return new SecretRestaurantDto(false, [], null);
        }

        var round = await _roundRepository.GetForDayAsync(GuessingRound.DateAt(DateTime.UtcNow), userId);

        return new SecretRestaurantDto(true, places, round is null ? null : await ToDtoAsync(round));
    }

    public async Task<DiscoveredPlacesDto> GetDiscoveredAsync(Guid userId)
    {
        var position = await _explorationApi.GetCurrentPositionAsync(userId);
        var places = await _roundReadRepository.GetDiscoveredAsync(userId);

        return new DiscoveredPlacesDto(
            position is null ? null : new LocationDto(position.Latitude, position.Longitude), places);
    }

    // The server cuts the photo, so a player cannot open more of it than the misses allow.
    public async Task<ImageContentDto> GetPhotoAsync(Guid roundId, int step, Guid userId)
    {
        var round = await _roundRepository.GetOwnedAsync(roundId, userId);
        if (round is null || step < 0 || step > round.OpenedPhotoStep)
        {
            throw new NotFoundException($"Step {step} of the photo is not open.");
        }

        var photo = await ReadPhotoAsync(await GetSecretAsync(round));

        return _imageCropper.Crop(photo, round.Secret.CropAt(step));
    }

    private async Task<GuessingRoundDto> ToDtoAsync(GuessingRound round)
    {
        var guesses = round.Guesses
            .OrderBy(guess => guess.Number)
            .Select(guess => new GuessDto(
                guess.Number, guess.FoodPlaceId, guess.IsCorrect, guess.Hint.SharedLabelCount, guess.Hint.Ring))
            .ToList();

        return new GuessingRoundDto(
            round.Id,
            guesses,
            GuessingRound.MaxGuesses - guesses.Count,
            round.OpenedPhotoStep,
            round.IsFinished,
            round.IsSolved,
            round.Points,
            round.IsFinished ? ToSecretDto(await GetSecretAsync(round)) : null,
            round.IsFinished ? await _roundReadRepository.GetDayStatisticsAsync(round.Date) : null);
    }

    private async Task<FoodPlace> GetSecretAsync(GuessingRound round)
    {
        return await _foodPlaceRepository.GetByIdAsync(round.Secret.FoodPlaceId)
            ?? throw new NotFoundException($"Food place {round.Secret.FoodPlaceId} does not exist.");
    }

    private async Task<ImageContentDto> ReadPhotoAsync(FoodPlace place)
    {
        var file = await _imageReadRepository.GetByIdAsync(place.PhotoId);
        var content = file is null ? null : await _imageStorage.ReadAsync(file.StoredFileName);

        return content ?? throw new NotFoundException($"Image {place.PhotoId} does not exist.");
    }

    private static SecretPlaceDto ToSecretDto(FoodPlace place)
    {
        return new SecretPlaceDto(
            place.Id,
            place.Name,
            new LocationDto(place.Location.Latitude, place.Location.Longitude),
            place.Kind,
            place.DishName,
            place.DishDescription);
    }
}
