using Hospitality.Application.Venues;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.VenueOverview;

public sealed class VenueOverviewQueries
{
    private readonly IVenueReadRepository _venueReadRepository;

    public VenueOverviewQueries(IVenueReadRepository venueReadRepository)
    {
        _venueReadRepository = venueReadRepository;
    }

    public async Task<VenueDto> GetVenueOfOwnerAsync(Guid ownerId)
    {
        return await _venueReadRepository.GetByOwnerAsync(ownerId)
            ?? throw new NotFoundException("You have no venue.");
    }
}
