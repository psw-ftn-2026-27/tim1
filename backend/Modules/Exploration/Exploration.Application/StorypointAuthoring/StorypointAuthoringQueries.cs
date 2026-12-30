using Exploration.Application.Tours;
using Shared.Domain.Exceptions;

namespace Exploration.Application.StorypointAuthoring;

public sealed class StorypointAuthoringQueries
{
    private readonly ITourReadRepository _tourReadRepository;

    public StorypointAuthoringQueries(ITourReadRepository tourReadRepository)
    {
        _tourReadRepository = tourReadRepository;
    }

    public async Task<List<StorypointDto>> GetStorypointsAsync(Guid tourId, Guid authorId)
    {
        var storypoints = await _tourReadRepository.GetStorypointsAsync(tourId, authorId);
        if (storypoints is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return storypoints;
    }
}
