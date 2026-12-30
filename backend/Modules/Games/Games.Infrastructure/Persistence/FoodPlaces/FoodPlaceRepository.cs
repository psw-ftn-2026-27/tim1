using Games.Application.FoodPlaces;
using Games.Domain.FoodPlaces;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.FoodPlaces;

internal sealed class FoodPlaceRepository : IFoodPlaceRepository
{
    private readonly GamesDbContext _dbContext;

    public FoodPlaceRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<FoodPlace?> GetByIdAsync(Guid id)
    {
        return _dbContext.FoodPlaces.SingleOrDefaultAsync(place => place.Id == id);
    }

    public async Task<IReadOnlyList<FoodPlace>> GetAllAsync()
    {
        return await _dbContext.FoodPlaces.ToListAsync();
    }

    public void Add(FoodPlace place)
    {
        _dbContext.FoodPlaces.Add(place);
    }
}
