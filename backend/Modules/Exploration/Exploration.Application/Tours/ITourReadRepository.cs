using Exploration.Application.KeypointAuthoring;
using Exploration.Application.KeypointVenueLinking;
using Exploration.Application.StorypointAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourSearching;
using Exploration.Domain.LocationSearches;
using Shared.Domain;

namespace Exploration.Application.Tours;

public interface ITourReadRepository
{
    Task<List<TourDto>> GetByAuthorAsync(Guid authorId);
    Task<List<LocatedTourDto>> GetPublishedAsync(TourSearchDto search, SearchArea? area, List<Guid> tourIds);
    Task<List<Guid>> GetPublishedIdsAsync();
    Task<List<string>> GetPublishedTagsAsync();
    Task<TourSearchResultDto> SearchPublishedAsync(string text, int limit);
    Task<TourDto?> GetByIdAsync(Guid tourId, Guid authorId);
    Task<List<KeypointDto>?> GetKeypointsAsync(Guid tourId, Guid authorId);
    Task<KeypointDto?> GetKeypointAsync(Guid tourId, Guid authorId, Guid keypointId);
    Task<KeypointVenueDto?> GetKeypointVenueAsync(Guid tourId, Guid authorId, Guid keypointId);
    Task<List<StorypointDto>?> GetStorypointsAsync(Guid tourId, Guid authorId);
}
