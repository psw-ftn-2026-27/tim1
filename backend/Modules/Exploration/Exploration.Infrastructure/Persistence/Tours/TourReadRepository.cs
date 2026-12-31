using Exploration.Application.KeypointAuthoring;
using Exploration.Application.KeypointVenueLinking;
using Exploration.Application.StorypointAuthoring;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourSearching;
using Exploration.Application.Tours;
using Exploration.Domain.LocationSearches;
using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Infrastructure.Search;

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

    public async Task<List<LocatedTourDto>> GetPublishedAsync(TourSearchDto search, SearchArea? area, List<Guid> tourIds)
    {
        var published = _dbContext.Tours.Where(tour => tour.Status == TourStatus.Published && tourIds.Contains(tour.Id));
        published = ApplyFilters(published, search);

        var tours = await published
            .Select(tour => new
            {
                Tour = new TourDto(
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
                    tour.Length),
                KeypointLocations = tour.Keypoints
                    .Select(keypoint => new CoordinateDto(keypoint.Location.Latitude, keypoint.Location.Longitude))
                    .ToList()
            })
            .ToListAsync();

        // The area is checked in memory, after the SQL filters, so the distance is measured
        // by the same Coordinate.DistanceTo the domain uses.
        // Tours published before keypoints were required have none, so they have no place on the map.
        return tours
            .Where(tour => tour.KeypointLocations.Count > 0)
            .Where(tour => area is null || tour.KeypointLocations.Any(location => IsInside(area, location)))
            .Select(tour => new LocatedTourDto(tour.Tour, tour.KeypointLocations[0]))
            .ToList();
    }

    private static bool IsInside(SearchArea area, CoordinateDto location)
    {
        var point = new Coordinate(location.Latitude, location.Longitude);
        return area.Center.DistanceTo(point) <= area.RadiusKm * 1000;
    }

    public Task<List<Guid>> GetPublishedIdsAsync()
    {
        return _dbContext.Tours
            .Where(tour => tour.Status == TourStatus.Published)
            .Select(tour => tour.Id)
            .ToListAsync();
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

    public async Task<TourSearchResultDto> SearchPublishedAsync(string text, int limit)
    {
        var query = SearchText.Normalize(text.Trim());
        var candidates = await _dbContext.Tours
            .Where(tour => tour.Status == TourStatus.Published)
            .Select(tour => new SearchCandidate
            {
                Id = tour.Id,
                Type = nameof(Tour),
                Title = tour.Name,
                Description = tour.Description,
                TitleSimilarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(tour.Name)),
                SecondarySimilarity = tour.Keypoints
                    .Where(keypoint => keypoint.PubliclyVisible)
                    .Select(keypoint => (double?)EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(keypoint.Name)))
                    .Max() ?? 0,
                DescriptionSimilarity = Math.Max(
                    EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(tour.Description)),
                    tour.Tags
                        .Select(tag => (double?)EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(tag)))
                        .Max() ?? 0)
            })
            .Where(SearchRanking.IsCandidate)
            .ToListAsync();

        return ToSearchResult(SearchRanking.Rank(text, candidates), limit);
    }

    private static TourSearchResultDto ToSearchResult(SearchOutcome outcome, int limit)
    {
        var hits = outcome.Hits
            .Take(limit)
            .Select(hit => new TourSearchHitDto(hit.Id, hit.Title, hit.Description!))
            .ToList();
        return new TourSearchResultDto(hits, outcome.Hits.Count, outcome.SuggestedWord, outcome.SuggestionSimilarity);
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
                    keypoint.PubliclyVisible,
                    keypoint.LegStory))
                .ToList())
            .FirstOrDefaultAsync();
    }

    public async Task<KeypointDto?> GetKeypointAsync(Guid tourId, Guid authorId, Guid keypointId)
    {
        var keypoints = await GetKeypointsAsync(tourId, authorId);
        return keypoints?.FirstOrDefault(keypoint => keypoint.Id == keypointId);
    }

    public async Task<KeypointVenueDto?> GetKeypointVenueAsync(Guid tourId, Guid authorId, Guid keypointId)
    {
        var keypoints = await _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => tour.Keypoints
                .Select(keypoint => new { keypoint.Id, keypoint.VenueId })
                .ToList())
            .FirstOrDefaultAsync();
        return keypoints?
            .Where(keypoint => keypoint.Id == keypointId)
            .Select(keypoint => new KeypointVenueDto(keypoint.VenueId))
            .FirstOrDefault();
    }

    // Null when the tour does not exist or belongs to another author, as for the keypoints.
    public Task<List<StorypointDto>?> GetStorypointsAsync(Guid tourId, Guid authorId)
    {
        return _dbContext.Tours
            .Where(tour => tour.Id == tourId && tour.AuthorId == authorId)
            .Select(tour => (List<StorypointDto>?)tour.Storypoints
                .Select(storypoint => new StorypointDto(
                    storypoint.Id,
                    storypoint.KeypointId,
                    storypoint.Kind,
                    storypoint.Name,
                    storypoint.Story,
                    new CoordinateDto(storypoint.Location.Latitude, storypoint.Location.Longitude),
                    storypoint.RadiusMeters))
                .ToList())
            .FirstOrDefaultAsync();
    }

    // The same fields as the global search (name, description, tags, public keypoint names),
    // so "Show all" lists what the header offered.
    private static IQueryable<Tour> ApplyTextSearch(IQueryable<Tour> tours, string title)
    {
        var text = SearchText.Normalize(title.Trim());
        return tours.Where(tour =>
            EF.Functions.TrigramsWordSimilarity(text, SearchText.Normalize(tour.Name)) >= SearchRanking.MatchThreshold
            || EF.Functions.TrigramsWordSimilarity(text, SearchText.Normalize(tour.Description)) >= SearchRanking.MatchThreshold
            || tour.Tags.Any(tag =>
                EF.Functions.TrigramsWordSimilarity(text, SearchText.Normalize(tag)) >= SearchRanking.MatchThreshold)
            || tour.Keypoints.Any(keypoint => keypoint.PubliclyVisible
                && EF.Functions.TrigramsWordSimilarity(text, SearchText.Normalize(keypoint.Name)) >= SearchRanking.MatchThreshold));
    }

    private static IQueryable<Tour> ApplyFilters(IQueryable<Tour> tours, TourSearchDto search)
    {
        if (!string.IsNullOrWhiteSpace(search.Title))
        {
            tours = ApplyTextSearch(tours, search.Title);
        }

        if (search.Difficulties.Count > 0)
        {
            tours = tours.Where(tour => search.Difficulties.Contains(tour.Difficulty));
        }

        if (search.Transports.Count > 0)
        {
            tours = tours.Where(tour => tour.TransportTimes.Any(time => search.Transports.Contains(time.Transport)));
        }

        if (search.MinLength is not null)
        {
            tours = tours.Where(tour => tour.Length >= search.MinLength);
        }

        if (search.MaxLength is not null)
        {
            tours = tours.Where(tour => tour.Length <= search.MaxLength);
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