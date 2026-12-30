using Games.Application.FoodPlaces;
using Games.Application.LocationChallenges;
using Games.Application.SecretRestaurant;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.FoodPlaces;

internal sealed class FoodPlaceReadRepository : IFoodPlaceReadRepository
{
    private readonly GamesDbContext _dbContext;

    public FoodPlaceReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<GuessablePlaceDto>> GetGuessableAsync()
    {
        return await _dbContext.FoodPlaces
            .AsNoTracking()
            .OrderBy(place => place.Name)
            .ThenBy(place => place.Id)
            .Select(place => new GuessablePlaceDto(
                place.Id,
                place.Name,
                new LocationDto(place.Location.Latitude, place.Location.Longitude),
                place.Kind,
                place.DishName,
                place.Labels))
            .ToListAsync();
    }
}
