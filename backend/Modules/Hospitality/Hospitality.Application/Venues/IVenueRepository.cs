using Hospitality.Domain.Venues;

namespace Hospitality.Application.Venues;

public interface IVenueRepository
{
    Task<Venue?> GetByOwnerAsync(Guid ownerId);
    void Add(Venue venue);
}
