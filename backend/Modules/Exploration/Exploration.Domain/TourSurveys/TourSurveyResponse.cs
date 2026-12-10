using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourSurveys;

/// <summary>A tourist's answer to a survey: the tours they would like. The tourist is known by ID only.</summary>
public sealed class TourSurveyResponse : Entity
{
    public Guid UserId { get; private set; }
    public List<TourDifficulty> Difficulties { get; private set; }
    public List<string> Tags { get; private set; }
    public Coordinate Location { get; private set; }
    public TransportMode? Transport { get; private set; }

    private TourSurveyResponse()
    {
        Difficulties = null!;
        Tags = null!;
        Location = null!;
    }

    internal TourSurveyResponse(Guid userId, List<TourDifficulty> difficulties, List<string> tags, Coordinate location, TransportMode? transport)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        Difficulties = null!;
        Tags = null!;
        Location = null!;
        Change(difficulties, tags, location, transport);
    }

    internal void Change(List<TourDifficulty> difficulties, List<string> tags, Coordinate location, TransportMode? transport)
    {
        var distinctDifficulties = (difficulties ?? []).Distinct().ToList();
        var distinctTags = (tags ?? [])
            .Select(tag => tag.Trim().ToLowerInvariant())
            .Where(tag => tag.Length > 0)
            .Distinct()
            .ToList();
        if (distinctDifficulties.Count == 0)
        {
            throw new DomainException("A response requires at least one difficulty.");
        }
        if (distinctTags.Count == 0)
        {
            throw new DomainException("A response requires at least one tag.");
        }
        if (location is null)
        {
            throw new DomainException("A response requires a location.");
        }

        Difficulties = distinctDifficulties;
        Tags = distinctTags;
        Location = location;
        Transport = transport;
    }
}
