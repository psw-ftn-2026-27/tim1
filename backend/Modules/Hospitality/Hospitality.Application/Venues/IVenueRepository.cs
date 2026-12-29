using Hospitality.Domain.Venues;

namespace Hospitality.Application.Venues;

public interface IVenueRepository
{
    void Add(Venue venue);
}
