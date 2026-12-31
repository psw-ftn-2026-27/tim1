using Games.Application.FoodPlaces;
using Games.Domain.FoodPlaces;
using Games.Domain.LocationChallenges;

namespace Games.Application.FoodPlaceManagement;

public sealed class FoodPlaceManagementService
{
    private readonly IFoodPlaceRepository _foodPlaceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FoodPlaceManagementService(IFoodPlaceRepository foodPlaceRepository, IUnitOfWork unitOfWork)
    {
        _foodPlaceRepository = foodPlaceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(CreateFoodPlaceDto dto)
    {
        var place = new FoodPlace(
            dto.Name,
            new Location(dto.Location.Latitude, dto.Location.Longitude),
            dto.Kind,
            dto.DishName,
            dto.DishDescription,
            dto.Labels,
            dto.PhotoId);

        _foodPlaceRepository.Add(place);
        await _unitOfWork.SaveChangesAsync();

        return place.Id;
    }
}
