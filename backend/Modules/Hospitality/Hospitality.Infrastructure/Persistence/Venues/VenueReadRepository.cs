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
                venue.OwnerId,
                venue.Name,
                venue.Type,
                venue.Address,
                venue.Location.Latitude,
                venue.Location.Longitude,
                venue.Phone,
                venue.HourlyCapacity))
            .FirstOrDefaultAsync();
    }

    public Task<List<VenueDto>> GetByIdsAsync(IReadOnlyCollection<Guid> venueIds)
    {
        return _dbContext.Venues
            .Where(venue => venueIds.Contains(venue.Id))
            .Select(venue => new VenueDto(
                venue.Id,
                venue.OwnerId,
                venue.Name,
                venue.Type,
                venue.Address,
                venue.Location.Latitude,
                venue.Location.Longitude,
                venue.Phone,
                venue.HourlyCapacity))
            .ToListAsync();
    }

    public Task<List<VenueDto>> GetAllAsync()
    {
        return _dbContext.Venues
            .OrderBy(venue => venue.Name)
            .Select(venue => new VenueDto(
                venue.Id,
                venue.OwnerId,
                venue.Name,
                venue.Type,
                venue.Address,
                venue.Location.Latitude,
                venue.Location.Longitude,
                venue.Phone,
                venue.HourlyCapacity))
            .ToListAsync();
    }
}
