using Exploration.Domain.Tours;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.TourSurveys;

/// <summary>
/// A survey an author publishes to learn what tours tourists want. The author is known by ID only.
/// A survey is published when it is created, can be closed and reopened, and a closed survey
/// can be deleted, which keeps the row but hides the survey for good.
/// </summary>
public sealed class TourSurvey : AggregateRoot
{
    public Guid AuthorId { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public TourSurveyStatus Status { get; private set; }

    private readonly List<TourSurveyResponse> _responses = [];
    public IReadOnlyList<TourSurveyResponse> Responses => _responses;

    private TourSurvey()
    {
        Name = null!;
        Description = null!;
    }

    public TourSurvey(Guid authorId, string name, string description)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A survey requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A survey requires a description.");
        }

        AuthorId = authorId;
        Name = name;
        Description = description;
        Status = TourSurveyStatus.Published;
    }

    public void Close()
    {
        if (Status != TourSurveyStatus.Published)
        {
            throw new DomainException("Only a published survey can be closed.");
        }

        Status = TourSurveyStatus.Closed;
    }

    public void Reopen()
    {
        if (Status != TourSurveyStatus.Closed)
        {
            throw new DomainException("Only a closed survey can be published again.");
        }

        Status = TourSurveyStatus.Published;
    }

    public void Delete()
    {
        if (Status != TourSurveyStatus.Closed)
        {
            throw new DomainException("Only a closed survey can be deleted.");
        }

        Status = TourSurveyStatus.Deleted;
    }

    public void AddResponse(Guid userId, List<TourDifficulty> difficulties, List<string> tags, Coordinate location, TransportMode? transport)
    {
        RequirePublished();
        if (_responses.Any(response => response.UserId == userId))
        {
            throw new DomainException("The tourist has already answered this survey.");
        }

        _responses.Add(new TourSurveyResponse(userId, difficulties, tags, location, transport));
    }

    public void ChangeResponse(Guid userId, List<TourDifficulty> difficulties, List<string> tags, Coordinate location, TransportMode? transport)
    {
        RequirePublished();

        FindResponse(userId).Change(difficulties, tags, location, transport);
    }

    public void DeleteResponse(Guid userId)
    {
        RequirePublished();

        _responses.Remove(FindResponse(userId));
    }

    private void RequirePublished()
    {
        if (Status != TourSurveyStatus.Published)
        {
            throw new DomainException("Only a published survey can be answered.");
        }
    }

    private TourSurveyResponse FindResponse(Guid userId)
    {
        var response = _responses.FirstOrDefault(response => response.UserId == userId);
        if (response is null)
        {
            throw new DomainException("The tourist has not answered this survey.");
        }
        return response;
    }
}
