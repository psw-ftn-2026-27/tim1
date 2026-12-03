using Exploration.Application.KeypointAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;

namespace Exploration.Infrastructure.Persistence.Tours;

internal sealed class TourReadRepository : ITourReadRepository
{
    private readonly ExplorationDbContext _dbContext;

    public TourReadRepository(ExplorationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<TourDto>> GetByAuthorAsync(Guid authorId)
    {
        return ProjectToDtos(_dbContext.Tours.Where(tour => tour.AuthorId == authorId)).ToListAsync();
    }

    public Task<List<TourDto>> GetPublishedAsync(TourSearchDto search, List<Guid> tourIds)
    {
        var published = _dbContext.Tours.Where(tour => tour.Status == TourStatus.Published && tourIds.Contains(tour.Id));
        published = ApplyFilters(published, search);

        return ProjectToDtos(published).ToListAsync();
    }

    public Task<List<string>> GetPublishedTagsAsync()
    {
        return _dbContext.Tours
            .Where(tour => tour.Status == TourStatus.Published)
            .SelectMany(tour => tour.Tags)
            .Distinct()
            .OrderBy(tag => tag)
            .ToListAsync();
    }

    public Task<TourDto?> GetByIdAsync(Guid tourId, Guid authorId)
    {
        return ProjectToDtos(_dbContext.Tours.Where(tour => tour.Id == tourId && tour.AuthorId == authorId))
            .FirstOrDefaultAsync();
    }

    // Null when the tour does not exist or belongs to another author, so an empty list stays distinguishable.
    public Task<List<KeypointDto>?> GetKeypointsAsync(Guid tourId, Guid authorId)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => (List<KeypointDto>?)tour.Keypoints
                .Select(keypoint => new KeypointDto(
                    keypoint.Id,
                    keypoint.Name,
                    keypoint.Description,
                    keypoint.ImageId,
                    keypoint.Secret,
                    new CoordinateDto(keypoint.Location.Latitude, keypoint.Location.Longitude),
                    keypoint.PubliclyVisible))
                .ToList())
            .FirstOrDefaultAsync();
    }

    public async Task<KeypointDto?> GetKeypointAsync(Guid tourId, Guid authorId, Guid keypointId)
    {
        var keypoints = await GetKeypointsAsync(tourId, authorId);
        return keypoints?.FirstOrDefault(keypoint => keypoint.Id == keypointId);
    }

    private static IQueryable<Tour> ApplyFilters(IQueryable<Tour> tours, TourSearchDto search)
    {
        if (!string.IsNullOrWhiteSpace(search.Title))
        {
            var title = search.Title.ToLower();
            tours = tours.Where(tour => tour.Name.ToLower().Contains(title));
        }

        if (search.Difficulties.Count > 0)
        {
            tours = tours.Where(tour => search.Difficulties.Contains(tour.Difficulty));
        }

        if (search.Transports.Count > 0)
        {
            tours = tours.Where(tour => tour.TransportTimes.Any(time => search.Transports.Contains(time.Transport)));
        }

        foreach (var tag in search.Tags)
        {
            tours = tours.Where(tour => tour.Tags.Any((t => t.ToLower().Equals(tag.ToLower()))));
        }

        return tours;
    }

    private static IQueryable<TourDto> ProjectToDtos(IQueryable<Tour> tours)
    {
        return tours
            .Select(tour => new TourDto(
                tour.Id,
                tour.AuthorId,
                tour.Name,
                tour.Description,
                tour.Difficulty,
                tour.Tags,
                tour.Status,
                tour.PublishedAt,
                tour.TransportTimes
                    .Select(time => new TransportTimeDto(time.Transport, time.Minutes))
                    .ToList(),
                new GroupSizeDto(tour.GroupSize.Min, tour.GroupSize.Max),
                tour.Length));
    }
}