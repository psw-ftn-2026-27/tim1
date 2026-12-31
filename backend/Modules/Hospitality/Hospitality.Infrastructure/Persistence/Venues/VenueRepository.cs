using Hospitality.Application.Venues;
using Hospitality.Domain.Venues;
using Microsoft.EntityFrameworkCore;

namespace Hospitality.Infrastructure.Persistence.Venues;

internal sealed class VenueRepository : IVenueRepository
{
    private readonly HospitalityDbContext _dbContext;

    public VenueRepository(HospitalityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Venue?> GetByOwnerAsync(Guid ownerId)
    {
        return _dbContext.Venues.FirstOrDefaultAsync(venue => venue.OwnerId == ownerId);
    }

    public void Add(Venue venue)
    {
        _dbContext.Venues.Add(venue);
    }
}
