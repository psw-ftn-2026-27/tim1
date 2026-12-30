using Hospitality.Application.Venues;
using Microsoft.EntityFrameworkCore;

namespace Hospitality.Infrastructure.Persistence.Venues;

internal sealed class VenueReadRepository : IVenueReadRepository
{
    private readonly HospitalityDbContext _dbContext;

    public VenueReadRepository(HospitalityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<VenueDto?> GetByOwnerAsync(Guid ownerId)
    {
        return _dbContext.Venues
            .Where(venue => venue.OwnerId == ownerId)
            .Select(venue => new VenueDto(
                venue.Id,
                venue.Name,
                venue.Type,
                venue.Address,
                venue.Location.Latitude,
                venue.Location.Longitude,
                venue.Phone))
            .FirstOrDefaultAsync();
    }
}
