using Exploration.Application.KeypointAuthoring;
using Exploration.Application.TourBrowsing;

namespace Exploration.Application.Tours;

public interface ITourReadRepository
{
    Task<List<TourDto>> GetByAuthorAsync(Guid authorId);
    Task<List<TourDto>> GetPublishedAsync(TourSearchDto search, List<Guid> tourIds);
    Task<List<string>> GetPublishedTagsAsync();
    Task<TourDto?> GetByIdAsync(Guid tourId, Guid authorId);
    Task<List<KeypointDto>?> GetKeypointsAsync(Guid tourId, Guid authorId);
    Task<KeypointDto?> GetKeypointAsync(Guid tourId, Guid authorId, Guid keypointId);
}
