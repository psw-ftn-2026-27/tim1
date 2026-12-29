using Hospitality.Application.Venues;
using Hospitality.Domain.Venues;

namespace Hospitality.Infrastructure.Persistence.Venues;

internal sealed class VenueRepository : IVenueRepository
{
    private readonly HospitalityDbContext _dbContext;

    public VenueRepository(HospitalityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Venue venue)
    {
        _dbContext.Venues.Add(venue);
    }
}
