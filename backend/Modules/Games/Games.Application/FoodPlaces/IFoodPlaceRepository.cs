using Games.Domain.FoodPlaces;

namespace Games.Application.FoodPlaces;

public interface IFoodPlaceRepository
{
    Task<FoodPlace?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<FoodPlace>> GetAllAsync();
    void Add(FoodPlace place);
}
