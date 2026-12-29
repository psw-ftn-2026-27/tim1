namespace Hospitality.Application.Venues;

public interface IVenueReadRepository
{
    Task<VenueDto?> GetByOwnerAsync(Guid ownerId);
}
