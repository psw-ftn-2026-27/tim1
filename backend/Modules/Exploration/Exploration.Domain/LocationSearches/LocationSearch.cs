using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.LocationSearches;

public sealed class LocationSearch : AggregateRoot
{
    public Guid UserId { get; private set; }
    public DateTime SearchedAt { get; private set; }
    public SearchArea Area { get; private set; }
    public SearchCriteria Criteria { get; private set; }
    public int ResultCount { get; private set; }

    private LocationSearch()
    {
        Area = null!;
        Criteria = null!;
    }

    public LocationSearch(Guid userId, SearchArea area, SearchCriteria criteria, int resultCount)
        : base(Guid.NewGuid())
    {
        if (area is null)
        {
            throw new DomainException("A location search requires a search area.");
        }

        UserId = userId;
        SearchedAt = DateTime.UtcNow;
        Area = area;
        Criteria = criteria;
        ResultCount = resultCount;
    }
}
