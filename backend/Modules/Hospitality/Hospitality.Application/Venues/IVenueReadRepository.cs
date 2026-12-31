namespace Hospitality.Application.Venues;

public interface IVenueReadRepository
{
    Task<VenueDto?> GetByOwnerAsync(Guid ownerId);
    Task<List<VenueDto>> GetByIdsAsync(IReadOnlyCollection<Guid> venueIds);
    Task<List<VenueDto>> GetAllAsync();
}
