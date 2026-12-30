using Games.Application.SecretRestaurant;

namespace Games.Application.FoodPlaces;

public interface IFoodPlaceReadRepository
{
    /// <summary>Every place a player can guess, ordered by name.</summary>
    Task<IReadOnlyList<GuessablePlaceDto>> GetGuessableAsync();
}
