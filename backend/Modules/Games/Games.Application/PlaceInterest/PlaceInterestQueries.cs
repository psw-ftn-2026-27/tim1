using Games.Application.FoodPlaces;
using Games.Application.GuessingRounds;
using Games.Domain.GuessingRounds;
using Shared.Domain.Exceptions;

namespace Games.Application.PlaceInterest;

public sealed class PlaceInterestQueries
{
    private readonly IFoodPlaceRepository _foodPlaceRepository;
    private readonly IGuessingRoundRepository _roundRepository;
    private readonly PlaceInterestCalculator _calculator;

    public PlaceInterestQueries(
        IFoodPlaceRepository foodPlaceRepository,
        IGuessingRoundRepository roundRepository,
        PlaceInterestCalculator calculator)
    {
        _foodPlaceRepository = foodPlaceRepository;
        _roundRepository = roundRepository;
        _calculator = calculator;
    }

    // A round belongs to the month in which it started, also when the player arrives in the next one.
    public async Task<IReadOnlyList<PlaceInterestDto>> GetForMonthAsync(int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new DomainException("The interest report requires a valid year and month.");
        }

        var firstDay = new DateOnly(year, month, 1);
        var places = await _foodPlaceRepository.GetAllAsync();
        var rounds = await _roundRepository.GetForDaysAsync(firstDay, firstDay.AddMonths(1).AddDays(-1));

        return _calculator.Calculate(places, rounds)
            .Join(
                places,
                interest => interest.FoodPlaceId,
                place => place.Id,
                (interest, place) => new PlaceInterestDto(
                    place.Id,
                    place.Name,
                    place.Kind,
                    place.DishName,
                    interest.SeenCount,
                    interest.DiscoveredCount,
                    interest.AverageGuesses,
                    interest.DirectionsCount,
                    interest.ArrivalCount,
                    interest.ArrivalRatePercent))
            .OrderByDescending(interest => interest.SeenCount)
            .ThenBy(interest => interest.Name)
            .ToList();
    }
}
